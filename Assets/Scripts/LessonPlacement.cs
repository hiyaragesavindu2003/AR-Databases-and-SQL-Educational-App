using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public sealed class LessonPlacement : MonoBehaviour
{
    readonly List<ARRaycastHit> hits = new();
    readonly List<RaycastResult> ui = new();
    Transform board;
    Camera viewer;
    ARRaycastManager rays;
    ARPlaneManager planes;
    ARAnchorManager anchors;
    ARAnchor anchor;
    Text status;
    bool pending;

    public void Begin(GameObject model, Camera desktop, Text hint)
    {
        board = model.transform;
        status = hint;
        desktop.gameObject.SetActive(false);
        board.gameObject.SetActive(false);
        SceneManager.LoadSceneAsync("LessonAR", LoadSceneMode.Additive).completed += _ =>
        {
            if (!this) return;
            viewer = Camera.main;
            rays = FindFirstObjectByType<ARRaycastManager>();
            planes = FindFirstObjectByType<ARPlaneManager>();
            anchors = FindFirstObjectByType<ARAnchorManager>();
            ResetPlacement();
        };
    }

    public void ResetPlacement()
    {
        if (pending || !board) return;
        board.SetParent(null);
        board.gameObject.SetActive(false);
        if (anchor) Destroy(anchor.gameObject);
        anchor = null;
        status.transform.parent.gameObject.SetActive(true);
        status.text = "Scan a table or floor, then tap the surface.";
    }

    void Update()
    {
        if (pending || anchor || !status) return;
        if (ARSession.state == ARSessionState.Unsupported)
        {
            status.text = "AR unavailable. Open Menu and choose Screen.";
            return;
        }
        if (!rays || !planes || !anchors || !viewer || !EventSystem.current) return;
        var touch = Touchscreen.current;
        if (touch == null || !touch.primaryTouch.press.wasPressedThisFrame) return;
        var point = touch.primaryTouch.position.ReadValue();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, ui);
        if (ui.Count > 0) return;
        if (ARSession.state == ARSessionState.SessionTracking &&
            rays.Raycast(point, hits, TrackableType.PlaneWithinPolygon))
        {
            foreach (var hit in hits)
            {
                var plane = planes.GetPlane(hit.trackableId);
                if (!plane || plane.alignment != PlaneAlignment.HorizontalUp ||
                    plane.trackingState != TrackingState.Tracking) continue;
                Place(hit.pose);
                return;
            }
        }
        status.text = "No horizontal surface yet. Move slowly and tap again.";
    }

    async void Place(Pose pose)
    {
        pending = true;
        status.text = "Placing lesson...";
        try
        {
            var result = await anchors.TryAddAnchorAsync(pose);
            if (!this || !board || !viewer || ARSession.state != ARSessionState.SessionTracking)
            {
                if (result.status.IsSuccess() && result.value) Destroy(result.value.gameObject);
                return;
            }
            if (!result.status.IsSuccess() || !result.value) return;
            anchor = result.value;
            Vector3 away = Vector3.ProjectOnPlane(anchor.transform.position - viewer.transform.position, Vector3.up);
            if (away.sqrMagnitude < .001f) away = Vector3.forward;
            float scale = Mathf.Clamp(Vector3.Distance(viewer.transform.position, pose.position) * .034f, .014f, .06f);
            board.SetParent(anchor.transform, false);
            board.localScale = Vector3.one * scale;
            board.SetPositionAndRotation(anchor.transform.position + Vector3.up * (5 * scale), Quaternion.LookRotation(away));
            board.gameObject.SetActive(true);
            status.transform.parent.gameObject.SetActive(false);
        }
        catch (Exception error) { Debug.LogWarning(error.Message); }
        finally
        {
            pending = false;
            if (status && !anchor) status.text = "Could not anchor the lesson. Tap to retry.";
        }
    }
}
