using System.Collections.Generic;
using UnityEngine;

// Measure in board coordinates so tilting the device never changes the fitted size.
[DefaultExecutionOrder(100)]
public sealed class LessonBoardFrame : MonoBehaviour
{
    readonly List<MeshRenderer> meshes = new();
    readonly Vector3[] corners = new Vector3[4];
    Camera viewer;
    Transform anchor;
    RectTransform top, bottom;
    Bounds bounds;
    bool dirty = true, tabletop, augmented;
    float placedScale, maximum;

    public bool Focused { get; private set; }
    public bool Placed => augmented && anchor && isActiveAndEnabled;
    public void ToggleFocus() { if (Placed) Focused = !Focused; }

    public void Configure(Camera camera, RectTransform header, RectTransform footer)
    {
        viewer = camera;
        SetPanels(header, footer);
    }

    public void SetPanels(RectTransform header, RectTransform footer)
    {
        top = header;
        bottom = footer;
    }

    public void Attach(Camera camera, Transform surface, bool flat = false, float maxScale = .08f)
    {
        viewer = camera;
        anchor = surface;
        augmented = true;
        tabletop = flat;
        maximum = maxScale;
        Focused = false;
        placedScale = 0;
        dirty = true;
    }

    void OnTransformChildrenChanged() => dirty = true;

    void Measure()
    {
        // Student Table uses XZ, with the header along +Z and the visible face along +Y.
        if (tabletop)
        {
            bounds = new Bounds(new Vector3(0, .025f, 0), new Vector3(.94f, .66f, .05f));
            dirty = false;
            return;
        }
        GetComponentsInChildren(false, meshes);
        bool first = true;
        var inverse = transform.worldToLocalMatrix;
        foreach (var mesh in meshes)
        {
            if (!mesh.enabled) continue;
            var matrix = inverse * mesh.localToWorldMatrix;
            var box = mesh.localBounds;
            if (mesh.transform is RectTransform label)
                box = new Bounds(label.rect.center, label.rect.size);
            var e = box.extents;
            for (int i = 0; i < 8; i++)
            {
                var point = matrix.MultiplyPoint3x4(box.center + new Vector3(
                    (i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (first) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
                first = false;
            }
        }
        dirty = first;
    }

    void LateUpdate()
    {
        if (!viewer || (augmented && !anchor)) return;
        if (dirty) Measure();
        if (dirty || bounds.size.x <= 0 || bounds.size.y <= 0) return;
        Rect area = Screen.safeArea;
        if (top)
        {
            top.GetWorldCorners(corners);
            area.yMax = Mathf.Min(area.yMax, corners[0].y);
        }
        if (bottom)
        {
            bottom.GetWorldCorners(corners);
            area.yMin = Mathf.Max(area.yMin, corners[1].y);
        }
        area.xMin += area.width * .09f;
        if (area.width <= 1 || area.height <= 1) return;
        if (!augmented)
        {
            if (!viewer.orthographic) return;
            float units = Mathf.Max(bounds.size.x / area.width, bounds.size.y / area.height) * 1.06f;
            viewer.orthographicSize = units * Screen.height * .5f;
            var offset = area.center - new Vector2(Screen.width, Screen.height) * .5f;
            var target = transform.TransformPoint(bounds.center);
            viewer.transform.position = new Vector3(target.x - offset.x * units,
                target.y - offset.y * units, viewer.transform.position.z);
            return;
        }
        float depth = Focused ? 1f : Mathf.Max(.25f, viewer.WorldToScreenPoint(anchor.position).z);
        var min = viewer.ScreenToWorldPoint(new Vector3(area.xMin, area.yMin, depth));
        var max = viewer.ScreenToWorldPoint(new Vector3(area.xMax, area.yMax, depth));
        var span = viewer.transform.InverseTransformVector(max - min);
        float fit = .92f * Mathf.Min(Mathf.Abs(span.x) / bounds.size.x, Mathf.Abs(span.y) / bounds.size.y);
        if (fit <= 0) return;
        if (placedScale <= 0)
        {
            placedScale = Mathf.Min(maximum, fit);
            if (tabletop && !Focused)
            {
                // Fit the front face around the tapped point, including the footer clearance.
                var point = viewer.WorldToScreenPoint(anchor.position);
                float roomX = Mathf.Min(point.x - area.xMin, area.xMax - point.x);
                float roomY = Mathf.Min(point.y - area.yMin, area.yMax - point.y);
                float available = 1.84f * Mathf.Min(roomX * Mathf.Abs(span.x) / (area.width * bounds.size.x),
                    roomY * Mathf.Abs(span.y) / (area.height * bounds.size.y));
                if (available < placedScale * .6f) Focused = true;
                else placedScale = Mathf.Min(placedScale, available);
            }
        }
        transform.rotation = viewer.transform.rotation * (tabletop ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity);
        transform.localScale = Vector3.one * (Focused ? fit : Mathf.Min(placedScale, fit));
        var center = Focused ? (min + max) * .5f : anchor.position;
        transform.position = center - transform.TransformVector(bounds.center);
    }
}
