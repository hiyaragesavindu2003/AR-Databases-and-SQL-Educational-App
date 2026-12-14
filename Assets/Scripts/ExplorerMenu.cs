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
    bool studentScreen;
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
        if (lesson == 0) studentPlacement = FindFirstObjectByType<ARSQLExplorer.StudentTable.StudentTableARPlacement>();
        if (lesson == 1)
            joinPlacement = FindFirstObjectByType<ARSQLExplorer.SQLJoin.SQLJoinARPlacement>();
        if (studentPlacement || joinPlacement || (lesson >= 2 && useAR))
        {
            Action(safe, "Focus", 0, .35f, .078f, .44f, () =>
            {
                if (joinPlacement) joinPlacement.ToggleFocus();
                else if (frame) frame.ToggleFocus();
            });
            focusButton = safe.Find("Focus").GetComponent<Button>();
            focusLabel = focusButton.GetComponentInChildren<Text>();
            focusButton.gameObject.SetActive(false);
        }
        if (lesson < 2) return;
        var controls = GameObject.Find(lesson == 4 ? "TransactionCanvas" : Titles[lesson] + "Canvas");
        if (controls)
        {
            var scale = controls.GetComponent<CanvasScaler>();
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            lessonControls = controls.transform;
        }
        var model = GameObject.Find(Models[lesson]);
        if (!model || !Camera.main) return;
        frame = model.AddComponent<LessonBoardFrame>();
        frame.Configure(Camera.main, null, null);
        if (!useAR) return;
        var hint = Box(safe, "Placement", .2f, .66f, .8f, .75f, Navy);
        var status = Label(hint, "Starting AR...", 29);
        var placement = gameObject.AddComponent<LessonPlacement>();
        placement.Begin(model, Camera.main, status);
        Action(safe, "Move", 0, .24f, .078f, .33f, placement.ResetPlacement);
    }

    ARSQLExplorer.SQLJoin.SQLJoinARPlacement joinPlacement;
    ARSQLExplorer.StudentTable.StudentTableARPlacement studentPlacement;
    LessonBoardFrame frame;
    Button focusButton;
    Text focusLabel;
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
        if (studentPlacement) frame = studentPlacement.Frame;
        if (focusButton)
        {
            bool visible = joinPlacement ? joinPlacement.State ==
                ARSQLExplorer.SQLJoin.SQLJoinARPlacement.PlacementState.Placed : frame && frame.Placed;
            focusButton.gameObject.SetActive(visible);
            if (visible) focusLabel.text = (joinPlacement ? joinPlacement.Focused : frame.Focused) ? "Anchor" : "Focus";
        }
        if (!lessonControls) return;
        var scaler = lessonControls.GetComponent<CanvasScaler>();
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        float scale = Mathf.Min(safe.rect.width / 1600f, safe.rect.height / 900f);
        RectTransform header = null, footer = null;
        foreach (RectTransform panel in lessonControls)
        {
            if (panel.anchorMax.y > .5f) header = panel;
            else footer = panel;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, panel.anchorMax.y);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1920);
            panel.localScale = Vector3.one * Mathf.Min(1, scale);
            var area = Screen.safeArea;
            float factor = lessonControls.GetComponent<Canvas>().scaleFactor;
            panel.anchoredPosition = new Vector2((area.center.x - Screen.width * .5f) / factor,
                (panel.anchorMax.y > .5f ? area.yMax - Screen.height : area.yMin) / factor);
        }
        if (frame) frame.SetPanels(header, footer);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
    }

    void Back()
    {
        if (studentScreen) { Menu(); return; }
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

    void ClearPage()
    {
        foreach (Transform child in safe) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
    }

    void StudentTable()
    {
        ClearPage();
        studentScreen = true;
        Action(safe, "Menu", .05f, .85f, .18f, .95f, Back);
        Label(Box(safe, "Title", .21f, .83f, .79f, .97f), "Student table", 54);
        Action(safe, "Reset", .82f, .85f, .95f, .95f, StudentTable);
        var info = Box(safe, "Inspector", .05f, .06f, .95f, .265f, Slate);
        var heading = Label(Box(info, "Concept", .03f, .54f, .97f, .93f), "3 records   /   3 attributes", 34, Mint);
        var body = Label(Box(info, "Explanation", .03f, .07f, .97f, .53f),
            "Select a column heading or a value to explore the table.", 31);
        // Row order matches the StudentTable_AR_Visualization prefab.
        string[,] cells = {
            { "Student_ID", "Name", "Age" },
            { "101", "Amal", "22" },
            { "102", "Nimal", "21" },
            { "103", "Kamal", "23" }
        };
        string[] descriptions = {
            "Each student needs a unique ID. Two students can share a name, but never an ID.",
            "Name is a text attribute. Different students can have the same name.",
            "Age is a numeric attribute. Several students can have the same age."
        };
        var grid = Box(safe, "Students", .05f, .31f, .95f, .8f);
        Button selected = null;
        Color header = new Color32(36, 75, 96, 255);
        for (int row = 0; row < 4; row++)
        for (int col = 0; col < 3; col++)
        {
            int r = row, c = col;
            float x = c / 3f, y = .75f - r * .25f;
            string value = cells[r, c];
            var cell = Box(grid, value, x, y, x + .33f, y + .24f, r == 0 ? header : Slate);
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = cell.GetComponent<Image>();
            var label = Label(cell, value, 36);
            if (r == 0) label.fontStyle = FontStyle.Bold;
            button.onClick.AddListener(() =>
            {
                if (selected)
                {
                    selected.targetGraphic.color = selected.transform.GetSiblingIndex() < 3 ? header : Slate;
                    selected.GetComponentInChildren<Text>().color = Color.white;
                }
                selected = button;
                button.targetGraphic.color = Mint;
                label.color = Navy;
                heading.text = (c == 0 ? "Primary key" : "Attribute") + "   /   " + cells[0, c];
                body.text = r == 0 ? descriptions[c] :
                    $"Record {r} contains {cells[r, 1]}, age {cells[r, 2]}. " +
                    (c == 0 ? $"ID {value} uniquely identifies this record." : $"The {cells[0, c]} value is {value}.");
            });
        }
    }

    void Menu()
    {
        studentScreen = false;
        ClearPage();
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
            Action(row, "Screen", .7f, .15f, .84f, .85f, () =>
            {
                useAR = false;
                if (n == 0) StudentTable();
                else Load(n == 1 ? "SQLJoin_EditorTest" : Lessons[n]);
            });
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
