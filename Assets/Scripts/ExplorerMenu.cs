using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ExplorerMenu : MonoBehaviour
{
    static readonly string[] Lessons = { "StudentTable_AR", "SQLJoin_AR", "Normalization_EditorTest",
        "Indexing_EditorTest", "Transactions_EditorTest" };
    static readonly string[] Titles = { "Student table", "SQL joins", "Normalization", "Indexing", "Transactions" };
    static readonly string[] Details = { "Inspect keys and records", "Combine students and marks",
        "Split a table into 3NF", "Compare a scan with a tree", "Commit or roll back a transfer" };
    static readonly string[] Models = { null, null, "NormalizationContent", "IndexingVisualization", "TransactionVisualization" };
    static readonly Color Navy = new Color32(11, 23, 43, 255);
    static readonly Color Slate = new Color32(28, 49, 77, 255);
    static readonly Color Mint = new Color32(87, 230, 195, 255);
    static bool showList, useAR;
    RectTransform safe;
    Font font;
    bool loading;
    int lesson;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        showList = useAR = false;
        SceneManager.sceneLoaded -= Open;
        SceneManager.sceneLoaded += Open;
    }

    static void Open(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        int index = System.Array.IndexOf(Lessons, scene.name);
        if (scene.name == "SQLJoin_EditorTest") index = 1;
        if (scene.name != "Home" && index < 0) return;
        var ui = new GameObject("Explorer", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster)).AddComponent<ExplorerMenu>();
        ui.lesson = index;
    }

    void Start()
    {
        if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (lesson < 0) Box(transform, "Background", 0, 0, 1, 1, Navy);
        safe = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
        safe.SetParent(transform, false);
        Layout();
        if (lesson < 0) { Menu(); return; }
        Action(safe, "Menu", 0, .46f, .078f, .55f, Back);
        if (lesson < 2) return;
        var controls = GameObject.Find(lesson == 4 ? "TransactionCanvas" : Titles[lesson] + "Canvas");
        if (controls)
        {
            var scale = controls.GetComponent<CanvasScaler>();
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            lessonControls = controls.transform;
        }
        if (!useAR) return;
        var model = GameObject.Find(Models[lesson]);
        if (!model || !Camera.main) return;
        var hint = Box(safe, "Placement", .2f, .66f, .8f, .75f, Navy);
        var status = Label(hint, "Starting AR...", 29);
        var placement = gameObject.AddComponent<LessonPlacement>();
        placement.Begin(model, Camera.main, status);
        Action(safe, "Move", 0, .35f, .078f, .44f, placement.ResetPlacement);
    }

    Transform lessonControls;
    void Layout()
    {
        var area = Screen.safeArea;
        var size = new Vector2(Screen.width, Screen.height);
        safe.anchorMin = area.min / size;
        safe.anchorMax = area.max / size;
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    void LateUpdate()
    {
        Layout();
        if (!lessonControls) return;
        var scaler = lessonControls.GetComponent<CanvasScaler>();
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        float scale = Mathf.Min(safe.rect.width / 1600f, safe.rect.height / 900f);
        foreach (RectTransform panel in lessonControls)
        {
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, panel.anchorMax.y);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1920);
            panel.localScale = Vector3.one * Mathf.Min(1, scale);
            var area = Screen.safeArea;
            float factor = lessonControls.GetComponent<Canvas>().scaleFactor;
            panel.anchoredPosition = new Vector2((area.center.x - Screen.width * .5f) / factor,
                (panel.anchorMax.y > .5f ? area.yMax - Screen.height : area.yMin) / factor);
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
    }

    void Back()
    {
        if (lesson >= 0) { showList = true; Load("Home"); }
        else if (showList) { showList = false; Menu(); }
        else Application.Quit();
    }

    void Load(string target)
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadSceneAsync(target);
    }

    void Menu()
    {
        foreach (Transform child in safe) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        if (!showList)
        {
            Label(Box(safe, "Series", .1f, .69f, .9f, .77f), "DATABASE LAB    /    05 LESSONS", 30, Mint);
            Label(Box(safe, "Title", .05f, .49f, .95f, .69f), "AR SQL Explorer", 100);
            Label(Box(safe, "Intro", .05f, .39f, .95f, .48f), "Explore relational databases on screen or in your space.", 34);
            Action(safe, "Choose a lesson", .33f, .18f, .67f, .31f, () => { showList = true; Menu(); });
            return;
        }
        Action(safe, "Home", .05f, .85f, .18f, .95f, Back);
        Label(Box(safe, "Title", .22f, .83f, .78f, .97f), "Choose a lesson", 54);
        for (int i = 0; i < Titles.Length; i++)
        {
            int n = i;
            float y = .67f - i * .15f;
            var row = Box(safe, Titles[i], .05f, y, .95f, y + .13f, Slate);
            Label(Box(row, "Number", 0, 0, .08f, 1), "0" + (i + 1), 34, Mint);
            Label(Box(row, "Name", .08f, 0, .33f, 1), Titles[i], 36).alignment = TextAnchor.MiddleLeft;
            Label(Box(row, "Aim", .33f, 0, .69f, 1), Details[i], 27).alignment = TextAnchor.MiddleLeft;
            if (i > 0) Action(row, "Screen", .7f, .15f, .84f, .85f,
                () => { useAR = false; Load(n == 1 ? "SQLJoin_EditorTest" : Lessons[n]); });
            Action(row, "AR", .86f, .15f, .98f, .85f, () => { useAR = true; Load(Lessons[n]); });
        }
    }

    static RectTransform Box(Transform parent, string title, float x, float y, float right, float top, Color? color = null)
    {
        var rect = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        if (color.HasValue) rect.gameObject.AddComponent<Image>().color = color.Value;
        return rect;
    }

    Text Label(RectTransform parent, string value, int size, Color? color = null)
    {
        var text = Box(parent, "Label", 0, 0, 1, 1).gameObject.AddComponent<Text>();
        text.font = font;
        text.color = color ?? Color.white;
        text.fontSize = text.resizeTextMaxSize = size;
        text.resizeTextMinSize = 14;
        text.resizeTextForBestFit = true;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    void Action(Transform parent, string title, float x, float y, float right, float top, UnityAction click)
    {
        var rect = Box(parent, title, x, y, right, top, Mint);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(click);
        Label(rect, title, 31, Navy).fontStyle = FontStyle.Bold;
    }
}
