using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;

// Isolated Module 1 AR input: original educational content and DatabaseCell behavior.
public sealed class StudentTableARInteraction : MonoBehaviour
{
    [SerializeField] private Camera arCamera;
    [SerializeField] private TMP_Text infoText;
    private Transform tableRoot;
    private DatabaseCell selectedCell;
    private int bindFrame;
    private Material textMaterial;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void Start()
    {
        if (arCamera == null || infoText == null)
        {
            Debug.LogError("Assign Module 1 AR camera and InfoText.", this);
            enabled = false;
            return;
        }
        textMaterial = new Material(infoText.fontSharedMaterial);
        textMaterial.SetColor("_FaceColor", Color.white);
        infoText.fontSharedMaterial = textMaterial;
        infoText.color = new Color(0.07f, 0.12f, 0.16f);
        infoText.alignment = TextAlignmentOptions.Center;
        infoText.fontSizeMax = 32;
        infoText.rectTransform.sizeDelta = new Vector2(-30, -10);
        infoText.text = "Scan a horizontal surface, then tap to place the Student Table.";
    }

    private void LateUpdate()
    {
        // Keep a two-line footer inside the phone's safe area in landscape.
        Rect safe = Screen.safeArea;
        var screen = new Vector2(Screen.width, Screen.height);
        var panel = InfoPanel;
        panel.anchorMin = (safe.min + safe.size * new Vector2(.012f, .015f)) / screen;
        panel.anchorMax = (safe.min + safe.size * new Vector2(.988f, .165f)) / screen;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }

    public RectTransform InfoPanel => infoText.transform.parent as RectTransform;

    public void ShowPlacementHint(string message)
    {
        if (!tableRoot && infoText && infoText.text != message) infoText.text = message;
    }

    public bool BindTable(Transform root)
    {
        if (root == null || arCamera == null || infoText == null || !isActiveAndEnabled) return false;
        ClearSelection();
        tableRoot = root;
        foreach (var label in root.GetComponentsInChildren<TextMeshPro>())
        {
            label.fontSharedMaterial = textMaterial;
            label.color = label.text == "Name" || label.text == "Age" ? Color.white : Color.black;
        }
        bindFrame = Time.frameCount;
        if (infoText != null)
            infoText.text = "Tap a cell in the Student Table to learn about primary keys, records, and attributes.";
        return true;
    }

    public void UnbindTable()
    {
        ClearSelection();
        tableRoot = null;
    }

    private void ClearSelection()
    {
        if (selectedCell != null) selectedCell.ResetCell();
        selectedCell = null;
    }

    private void Update()
    {
        if (tableRoot == null || arCamera == null || Time.frameCount <= bindFrame ||
            ARSession.state != ARSessionState.SessionTracking) return;
        var touch = Touchscreen.current;
        if (touch == null || !touch.primaryTouch.press.wasPressedThisFrame || EventSystem.current == null) return;
        Vector2 position = touch.primaryTouch.position.ReadValue();
        uiHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
        if (uiHits.Count != 0) return;
        if (!Physics.Raycast(arCamera.ScreenPointToRay(position), out var hit)) return;
        var cell = hit.collider.GetComponentInParent<DatabaseCell>();
        if (cell == null || !cell.isActiveAndEnabled || !cell.transform.IsChildOf(tableRoot)) return;
        ClearSelection();
        cell.SelectCell();
        selectedCell = cell;
        ShowCellInformation(cell);
    }

    private void OnDestroy()
    {
        if (textMaterial != null) Destroy(textMaterial);
    }

    void ShowCellInformation(DatabaseCell cell)
    {
        if (infoText == null)
        {
            Debug.LogWarning("InfoText is not assigned!");
            return;
        }

        infoText.text = cell.isPrimaryKey
            ? cell.cellName + "   /   Primary key\nStudent_ID uniquely identifies each student."
            : cell.cellName + "   /   Student record\nEach row represents one student. Each column describes an attribute.";
    }
}
