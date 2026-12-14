using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class ExplorerNavigationTests
{
#if UNITY_EDITOR
    [UnityTest]
    public IEnumerator StudentLabelsStayInsideTheirCells()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Modules/StudentTable/Prefabs/StudentTable_AR_Visualization.prefab");
        var table = Object.Instantiate(prefab);
        try
        {
            table.transform.rotation = Quaternion.Euler(-74, 28, 12);
            table.transform.localScale = Vector3.one * .42f;
            yield return null;
            var cells = table.GetComponentsInChildren<BoxCollider>();
            Assert.AreEqual(12, cells.Length);
            foreach (var cell in cells)
            {
                var label = cell.GetComponentInChildren<TMPro.TextMeshPro>();
                Assert.IsNotNull(label, cell.name);
                Assert.AreEqual(new Vector3(.3f, .05f, .15f), cell.transform.localScale, cell.name);
                label.ForceMeshUpdate();
                var mesh = label.mesh;
                Assert.Greater(mesh.vertexCount, 0, cell.name);
                var center = cell.transform.InverseTransformPoint(label.transform.TransformPoint(mesh.bounds.center));
                Assert.Less(Mathf.Abs(center.x), .05f, label.text + " horizontal center " + center);
                Assert.Less(Mathf.Abs(center.z), .1f, label.text + " vertical center " + center);
                foreach (var vertex in mesh.vertices)
                {
                    var p = cell.transform.InverseTransformPoint(label.transform.TransformPoint(vertex));
                    Assert.Less(Mathf.Abs(p.x), .5f, label.text + " width " + p);
                    Assert.Less(Mathf.Abs(p.z), .5f, label.text + " height " + p);
                    Assert.Greater(p.y, .5f, label.text + " face " + p);
                }
            }
        }
        finally { Object.Destroy(table); }
    }
#endif

    static void Press(string path)
    {
        var target = GameObject.Find(path);
        Assert.IsNotNull(target, path);
        var button = target.GetComponent<Button>();
        Assert.IsTrue(button && button.IsInteractable(), path);
        button.onClick.Invoke();
    }

    static IEnumerator WaitForScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator SharedARLoadsOncePerLesson()
    {
        yield return SceneManager.LoadSceneAsync("Home");
        yield return null;
        if (GameObject.Find("Choose a lesson")) Press("Choose a lesson");
        foreach (var name in new[] { "Normalization", "Indexing", "Transactions" })
        {
            Press(name + "/AR");
            yield return WaitForScene(name + "_EditorTest");
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!SceneManager.GetSceneByName("LessonAR").isLoaded && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            Assert.AreEqual(2, SceneManager.sceneCount);
            Assert.IsNotNull(Camera.main);
            Assert.AreEqual("LessonAR", Camera.main.gameObject.scene.name);
            Press("Move");
            Press("Menu");
            yield return WaitForScene("Home");
            Assert.IsFalse(SceneManager.GetSceneByName("LessonAR").isLoaded);
        }
        Press("Home");
    }

    [UnityTest]
    public IEnumerator ScreenLessonsReturnToThePicker()
    {
        yield return SceneManager.LoadSceneAsync("Home");
        yield return null;
        Press("Choose a lesson");
        Assert.IsNotNull(GameObject.Find("Student table/AR"));
        Press("Student table/Screen");
        Press("Students/Student_ID");
        StringAssert.Contains("unique ID", GameObject.Find("Explanation/Label").GetComponent<Text>().text);
        Press("Students/102");
        StringAssert.Contains("Nimal, age 21", GameObject.Find("Explanation/Label").GetComponent<Text>().text);
        Press("Reset");
        Assert.IsNotNull(GameObject.Find("Students/Amal"));
        Press("Menu");
        foreach (var name in new[] { "SQL joins", "Normalization", "Indexing", "Transactions" })
        {
            Assert.IsNotNull(GameObject.Find(name + "/AR"));
            Press(name + "/Screen");
            yield return WaitForScene((name == "SQL joins" ? "SQLJoin" : name) + "_EditorTest");
            if (name == "SQL joins")
            {
                Press("FULL OUTER JOIN");
                Press("Show All");
                yield return null;
                var camera = Camera.main;
                Assert.IsTrue(camera.orthographic);
                var top = GameObject.Find("JOIN Controls").GetComponent<RectTransform>();
                var bottom = GameObject.Find("Step Explanation").GetComponent<RectTransform>();
                var corners = new Vector3[4];
                top.GetWorldCorners(corners);
                float ceiling = corners[0].y;
                bottom.GetWorldCorners(corners);
                float floor = corners[1].y;
                var cells = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                int count = 0;
                foreach (var cell in cells)
                {
                    if (!cell.name.StartsWith("Cell_")) continue;
                    count++;
                    Assert.GreaterOrEqual(camera.WorldToScreenPoint(cell.bounds.min).y, floor - 1, cell.name);
                    Assert.LessOrEqual(camera.WorldToScreenPoint(cell.bounds.max).y, ceiling + 1, cell.name);
                }
                Assert.GreaterOrEqual(count, 30, "Expected source and result cells");
            }
            else
            {
                Press("Next Step");
                yield return null;
                Press(name == "Normalization" ? "Show 3NF" : "Show All");
                yield return null;
                yield return null;
                var canvas = GameObject.Find(name == "Transactions" ? "TransactionCanvas" : name + "Canvas");
                var area = Screen.safeArea;
                var corners = new Vector3[4];
                foreach (RectTransform panel in canvas.transform)
                {
                    panel.GetWorldCorners(corners);
                    if (panel.anchorMax.y > .5f) area.yMax = corners[0].y;
                    else area.yMin = corners[1].y;
                }
                int count = 0;
                foreach (var cell in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!cell.name.StartsWith("Cell_")) continue;
                    count++;
                    Assert.IsTrue(area.Contains(Camera.main.WorldToScreenPoint(cell.bounds.min)), name + " lower edge");
                    Assert.IsTrue(area.Contains(Camera.main.WorldToScreenPoint(cell.bounds.max)), name + " upper edge");
                }
                Assert.Greater(count, 5);
            }
            yield return null;
            Press("Menu");
            yield return WaitForScene("Home");
        }
        Press("Home");
        Assert.IsNotNull(GameObject.Find("Choose a lesson"));
    }

    [UnityTest]
    public IEnumerator SteepCameraKeepsBothBoardOrientationsReadable()
    {
        var camera = new GameObject("Test viewer").AddComponent<Camera>();
        var anchor = new GameObject("Test surface").transform;
        var frameType = System.Type.GetType("LessonBoardFrame, Assembly-CSharp", true);
        try
        {
            foreach (bool flat in new[] { true, false })
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                board.SetParent(anchor, false);
                var frame = board.gameObject.AddComponent(frameType);
                camera.transform.rotation = Quaternion.Euler(88, 35, 0);
                anchor.position = camera.transform.forward;
                frameType.GetMethod("Attach").Invoke(frame, new object[] { camera, anchor, flat, 1f });
                yield return null;
                Vector3 normal = flat ? board.up : -board.forward;
                Assert.Greater(Vector3.Dot(normal, -camera.transform.forward), .999f);
                frameType.GetMethod("ToggleFocus").Invoke(frame, null);
                camera.transform.rotation = Quaternion.Euler(20, 80, 0);
                yield return null;
                var center = camera.WorldToViewportPoint(board.position);
                Assert.That(center.x, Is.InRange(.4f, .7f));
                Assert.That(center.y, Is.InRange(.4f, .6f));
                frameType.GetMethod("ToggleFocus").Invoke(frame, null);
                yield return null;
                Assert.Less(Vector3.Distance(board.position, anchor.position), .05f);
                Object.Destroy(board.gameObject);
            }
        }
        finally
        {
            Object.Destroy(camera.gameObject);
            Object.Destroy(anchor.gameObject);
        }
    }
}
