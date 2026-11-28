using System.Collections.Generic;
using System.Globalization;
using ARSQLExplorer.SQLJoin;
using TMPro;
using UnityEngine;

namespace ARSQLExplorer.Indexing
{
    public sealed class IndexingVisualization : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material cellMaterial;
        private Material textMaterial;
        private IndexSearchModel model;
        private readonly List<JoinRowView> rows = new List<JoinRowView>();
        private readonly Dictionary<IndexNode, Renderer> nodes = new Dictionary<IndexNode, Renderer>();
        private MaterialPropertyBlock properties;
        private LineRenderer pointer;
        private TextMeshPro scanResult, indexResult;
        private static readonly Color Blue = new Color(0.3f, 0.6f, 1);
        private static readonly Color Green = new Color(0.3f, 0.85f, 0.4f);
        private static readonly Color Amber = new Color(1, 0.7f, 0.25f);
        private static readonly Color Neutral = new Color(0.83f, 0.9f, 0.94f);

        public bool Initialize(IndexSearchModel value)
        {
            if (model != null) return ReferenceEquals(model, value);
            if (value == null || font == null || font.material == null || cellMaterial == null ||
                cellMaterial.shader == null || !cellMaterial.shader.isSupported)
            {
                Debug.LogError("Indexing visualization requires data, an explicit font and supported material.", this);
                return false;
            }
            model = value;
            properties = new MaterialPropertyBlock();
            textMaterial = new Material(font.material);
            textMaterial.SetColor("_FaceColor", Color.white);
            Label("STUDENTS - BASE TABLE", new Vector3(-7.1f, 4.05f, -0.1f), 7, 0.6f, 3.4f);
            Label("INDEX - balanced search tree model", new Vector3(5, 4.05f, -0.1f), 12, 0.6f, 3.4f);
            AddRow(new[] { "Row", "Student_ID\n[unique]", "Name" }, 0, true);
            for (int i = 0; i < model.Students.Count; i++)
                AddRow(new[] { Number(i + 1), Number(model.Students[i].StudentId), model.Students[i].Name }, i + 1, false);
            BuildNode(model.Root, 5, 3.15f, 3);
            scanResult = Label("", new Vector3(-7.1f, -3.45f, -0.1f), 7, 0.9f, 3);
            indexResult = Label("", new Vector3(5, -3.45f, -0.1f), 12, 0.9f, 3);
            pointer = Line("Index-to-base-row pointer", Green, 4);
            pointer.gameObject.SetActive(false);
            return true;
        }

        public void Show(IndexPlayback playback)
        {
            foreach (var row in rows) row.RestoreColors();
            foreach (var item in nodes) Tint(item.Value, Neutral);
            pointer.gameObject.SetActive(false);
            var trace = playback.Trace;
            for (int i = 0; i < playback.ScanShown; i++)
            {
                int sourceRow = trace.ScanRows[i];
                bool match = model.Students[sourceRow].StudentId == trace.Target;
                rows[sourceRow].Highlight(match ? Green : Blue);
            }
            for (int i = 0; i < playback.IndexShown; i++)
            {
                var node = trace.IndexNodes[i];
                bool match = node.Student.StudentId == trace.Target;
                Tint(nodes[node], match ? Green : Blue);
            }
            if (playback.Complete && trace.Match == null)
            {
                if (trace.ScanRows.Count > 0) rows[trace.ScanRows[trace.ScanRows.Count - 1]].Highlight(Amber);
                if (trace.IndexNodes.Count > 0) Tint(nodes[trace.IndexNodes[trace.IndexNodes.Count - 1]], Amber);
            }
            if (playback.RowFetched)
            {
                var node = trace.IndexNodes[trace.IndexNodes.Count - 1];
                rows[node.SourceRow].Highlight(Green);
                Vector3 start = transform.InverseTransformPoint(nodes[node].transform.TransformPoint(new Vector3(0, 0.6f, -1.5f)));
                Vector3 end = transform.InverseTransformPoint(rows[node.SourceRow].KeyConnectionPoint(1));
                pointer.SetPosition(0, start);
                pointer.SetPosition(1, new Vector3(-2.8f, start.y, -0.2f));
                pointer.SetPosition(2, new Vector3(-2.8f, end.y, -0.2f));
                pointer.SetPosition(3, end);
                pointer.gameObject.SetActive(true);
            }
            scanResult.text = "Scan result: " + Result(playback.ScanComplete, trace.Match);
            indexResult.text = "Index result: " + Result(playback.IndexComplete, trace.Match);
        }

        private static string Result(bool complete, IndexStudent match) => !complete ? "pending"
            : match == null ? "0 rows (not found)" : Number(match.StudentId) + " | " + match.Name + " (1 row)";

        private void AddRow(string[] values, int index, bool header)
        {
            var row = new GameObject(header ? "Header" : "Row_" + index).AddComponent<JoinRowView>();
            row.transform.SetParent(transform, false);
            row.transform.localPosition = new Vector3(-10.5f, 3.15f - index * 0.65f, 0);
            row.Build(values, new[] { 1.4f, 2.4f, 3f }, 1, header, cellMaterial, font, textMaterial: textMaterial);
            if (!header) rows.Add(row);
        }

        private void BuildNode(IndexNode node, float x, float y, float spread)
        {
            if (node == null) return;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Index_" + node.Student.StudentId;
            cube.transform.SetParent(transform, false);
            cube.transform.localPosition = new Vector3(x, y, 0);
            cube.transform.localScale = new Vector3(1.65f, 0.85f, 0.12f);
            var renderer = cube.GetComponent<Renderer>();
            renderer.sharedMaterial = cellMaterial;
            Tint(renderer, Neutral);
            nodes.Add(node, renderer);
            Label(Number(node.Student.StudentId) + "\nrow " + Number(node.SourceRow + 1),
                new Vector3(x, y, -0.09f), 1.5f, 0.8f, 2.8f, new Color(0.03f, 0.08f, 0.12f));
            if (node.Left != null)
            {
                Edge(x, y, x - spread, y - 1.6f);
                BuildNode(node.Left, x - spread, y - 1.6f, spread / 2);
            }
            if (node.Right != null)
            {
                Edge(x, y, x + spread, y - 1.6f);
                BuildNode(node.Right, x + spread, y - 1.6f, spread / 2);
            }
        }

        private void Edge(float x, float y, float nextX, float nextY)
        {
            var line = Line("Index branch", new Color(0.6f, 0.75f, 0.9f), 2);
            line.SetPosition(0, new Vector3(x, y - 0.45f, 0));
            line.SetPosition(1, new Vector3(nextX, nextY + 0.45f, 0));
        }

        private LineRenderer Line(string title, Color color, int count)
        {
            var line = new GameObject(title).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = cellMaterial;
            line.useWorldSpace = false;
            line.positionCount = count;
            line.startWidth = line.endWidth = 0.045f;
            line.startColor = line.endColor = color;
            // URP Unlit does not need to honor LineRenderer vertex colors.
            Tint(line, color);
            line.numCapVertices = 3;
            return line;
        }

        private TextMeshPro Label(string text, Vector3 position, float width, float height, float size, Color? color = null)
        {
            var label = new GameObject("Label", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.transform.localPosition = position;
            label.font = font;
            label.fontSharedMaterial = textMaterial;
            label.text = text;
            label.fontSize = size;
            label.color = color ?? Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width, height);
            return label;
        }

        private void Tint(Renderer renderer, Color color)
        {
            properties.Clear();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
        private void OnDestroy() { if (textMaterial != null) Destroy(textMaterial); }
    }
}
