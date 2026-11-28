using System.Collections.Generic;
using ARSQLExplorer.SQLJoin;
using TMPro;
using UnityEngine;

namespace ARSQLExplorer.Normalization
{
    // Reuses the existing generic row renderer, without changing JOIN data or behavior.
    public sealed class NormalizationTableView : MonoBehaviour
    {
        private readonly List<JoinRowView> rows = new List<JoinRowView>();

        public void Build(string title, string[] headers, float[] widths, List<string[]> values,
            Material cells, TMP_FontAsset font, Material textMaterial)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            rows.Clear();
            float width = 0;
            foreach (float item in widths) width += item;
            var label = new GameObject("Title", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.font = font;
            label.fontSharedMaterial = textMaterial;
            label.text = title;
            label.fontSize = 4;
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width, 0.6f);
            label.transform.localPosition = new Vector3(width / 2, 0.75f, -0.075f);
            AddRow(headers, widths, 0, true, cells, font, textMaterial);
            foreach (var row in values) AddRow(row, widths, rows.Count + 1, false, cells, font, textMaterial);
        }

        public void HighlightRow(int index, Color color)
        {
            if (index >= 0 && index < rows.Count) rows[index].Highlight(color);
        }

        private void AddRow(string[] values, float[] widths, int index, bool header,
            Material cells, TMP_FontAsset font, Material textMaterial)
        {
            var row = new GameObject(header ? "Header" : "Row_" + index).AddComponent<JoinRowView>();
            row.transform.SetParent(transform, false);
            row.transform.localPosition = new Vector3(0, -index * 0.65f, 0);
            row.Build(values, widths, 0, header, cells, font, textMaterial: textMaterial);
            if (!header) rows.Add(row);
        }
    }
}
