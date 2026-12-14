using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class ExplorerNavigationTests
{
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
            Press(name == "SQL joins" ? "INNER JOIN" : "Next Step");
            yield return null;
            Press("Menu");
            yield return WaitForScene("Home");
        }
        Press("Home");
        Assert.IsNotNull(GameObject.Find("Choose a lesson"));
    }
}
