using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// UI construction: the in-game Canvas prefab (HUD + screens) and the main menu canvas.
public static partial class SpearsGameBuilder
{
    static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.1f, 0.88f);
    static readonly Color Accent = new Color(1f, 0.82f, 0.2f);

    static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rt = UIRect(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image UIImage(RectTransform rt, Color color, bool raycast = false)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static TextMeshProUGUI UIText(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
        string content, int fontSize, TextAlignmentOptions align, Color color, bool bold = false)
    {
        RectTransform rt = UIRect(name, parent, anchor, pivot, pos, size);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = color;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Button with a label. The onClick listener is added later (see Hook) or passed in here.</summary>
    static Button UIButton(string name, Transform parent, Vector2 pos, string label, Color color, UnityAction onClick = null)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        RectTransform rt = UIRect(name, parent, c, c, pos, new Vector2(340f, 72f));
        Image img = UIImage(rt, color, true);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.8f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        b.colors = cb;
        UIText("Text (TMP)", rt, c, c, Vector2.zero, rt.sizeDelta, label, 30, TextAlignmentOptions.Center, Color.white, true);
        if (onClick != null) UnityEventTools.AddPersistentListener(b.onClick, onClick);
        return b;
    }

    static GameObject NewCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return go;
    }

    /// <summary>Full-screen dim overlay with a centred box, a title and a body text.</summary>
    static RectTransform StateScreen(string name, Transform parent, string title, Color titleColor, string body = "")
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        RectTransform dim = Stretch(name, parent);
        UIImage(dim, new Color(0f, 0f, 0f, 0.65f), true);
        RectTransform box = UIRect("Box", dim, c, c, Vector2.zero, new Vector2(820f, 640f));
        UIImage(box, new Color(0.08f, 0.09f, 0.14f, 0.95f));
        UIImage(UIRect("TopBar", box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(820f, 14f)), titleColor);
        UIText("Title Text", box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(780f, 110f),
            title, 80, TextAlignmentOptions.Center, titleColor, true);
        UIText("Body Text", box, c, c, new Vector2(0f, 50f), new Vector2(720f, 260f), body, 32, TextAlignmentOptions.Center, Color.white);
        return box;
    }

    static void BuildCanvasPrefab()
    {
        GameObject canvas = NewCanvas("Canvas");
        Transform root = canvas.transform;
        Vector2 c = new Vector2(0.5f, 0.5f);
        Color grey = new Color(0.35f, 0.37f, 0.45f);
        Color green = new Color(0.15f, 0.65f, 0.3f);

        // ---------------- HUD ----------------
        RectTransform hud = Stretch("HUD", root);

        // Score (top-left)
        RectTransform scoreBox = UIRect("Score Panel", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(400f, 120f));
        UIImage(scoreBox, PanelColor);
        UIText("Score Text", scoreBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(360f, 56f),
            "SCORE  00000", 42, TextAlignmentOptions.Left, Accent, true);
        UIText("Gem Text", scoreBox, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 12f), new Vector2(360f, 40f),
            "GEMS  0 / 0", 28, TextAlignmentOptions.Left, new Color(0.4f, 0.95f, 1f));

        // Health (top-right)
        RectTransform healthBox = UIRect("Health Panel", hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(400f, 120f));
        UIImage(healthBox, PanelColor);
        UIText("Health Text", healthBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -10f), new Vector2(360f, 44f),
            "HEALTH  5 / 5", 30, TextAlignmentOptions.Left, Color.white, true);
        RectTransform iconRow = UIRect("Health Icons", healthBox, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 14f), new Vector2(360f, 48f));
        for (int i = 0; i < 5; i++)
        {
            RectTransform icon = UIRect("Health Icon " + (i + 1), iconRow, new Vector2(0f, 0.5f), c, new Vector2(26f + i * 66f, 0f), new Vector2(34f, 34f));
            icon.localEulerAngles = new Vector3(0f, 0f, 45f);
            UIImage(icon, new Color(0.95f, 0.2f, 0.3f));
        }

        // Level + timer (top-centre)
        RectTransform levelBox = UIRect("Level Panel", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(600f, 104f));
        UIImage(levelBox, PanelColor);
        UIText("Level Text", levelBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(580f, 40f),
            "LEVEL 1", 26, TextAlignmentOptions.Center, Color.white, true);
        UIText("Timer Text", levelBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(300f, 52f),
            "0:00", 42, TextAlignmentOptions.Center, Accent, true);

        // Dash (bottom-left)
        RectTransform dashBox = UIRect("Dash Panel", hud, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(300f, 64f));
        UIImage(dashBox, PanelColor);
        UIText("Dash Text", dashBox, c, c, Vector2.zero, new Vector2(270f, 44f),
            "DASH  READY", 26, TextAlignmentOptions.Left, new Color(0.3f, 0.85f, 1f), true);

        // Controls reminder (bottom-right)
        RectTransform controlsBox = UIRect("Controls Panel", hud, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(1060f, 48f));
        UIImage(controlsBox, PanelColor);
        UIText("Controls Text", controlsBox, c, c, Vector2.zero, new Vector2(1030f, 40f),
            "WASD move   |   MOUSE aim   |   CLICK throw   |   SPACE jump   |   SHIFT dash   |   ESC pause",
            22, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.9f));

        // Hint box (bottom-centre)
        RectTransform hintBox = UIRect("Hint Box", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1100f, 110f));
        UIImage(hintBox, PanelColor);
        UIText("Hint Text", hintBox, c, c, Vector2.zero, new Vector2(1040f, 100f), "Hint", 30, TextAlignmentOptions.Center, Color.white);

        // Banner (upper centre)
        RectTransform bannerBox = UIRect("Banner Box", hud, new Vector2(0.5f, 0.7f), c, Vector2.zero, new Vector2(900f, 210f));
        UIImage(bannerBox, new Color(0.05f, 0.06f, 0.1f, 0.6f));
        UIText("Banner Text", bannerBox, c, c, Vector2.zero, new Vector2(860f, 200f), "LEVEL 1", 70, TextAlignmentOptions.Center, Color.white, true);

        // ---------------- Screens (buttons are wired to the Game Manager in each scene) ----------------
        RectTransform pauseBox = StateScreen("Pause Screen", root, "PAUSED", Color.white,
            "Reach the golden goal pad.\nSpears smash crates and boulders and trigger targets.\nAvoid everything red.");
        UIButton("Resume Button", pauseBox, new Vector2(-190f, -220f), "RESUME", new Color(0.16f, 0.45f, 0.9f));
        UIButton("Menu Button", pauseBox, new Vector2(190f, -220f), "MAIN MENU", grey);

        RectTransform completeBox = StateScreen("Level Complete Screen", root, "LEVEL COMPLETE", Accent);
        UIButton("Continue Button", completeBox, new Vector2(0f, -220f), "CONTINUE", green);

        RectTransform overBox = StateScreen("Game Over Screen", root, "GAME OVER", new Color(1f, 0.25f, 0.25f));
        UIButton("Restart Button", overBox, new Vector2(-190f, -220f), "TRY AGAIN", new Color(0.8f, 0.25f, 0.25f));
        UIButton("Menu Button", overBox, new Vector2(190f, -220f), "MAIN MENU", grey);

        RectTransform winBox = StateScreen("Win Screen", root, "YOU WIN!", new Color(0.3f, 1f, 0.45f));
        UIButton("Restart Button", winBox, new Vector2(-190f, -220f), "PLAY AGAIN", green);
        UIButton("Menu Button", winBox, new Vector2(190f, -220f), "MAIN MENU", grey);

        // Everything that only shows at certain moments starts hidden.
        hintBox.gameObject.SetActive(false);
        bannerBox.gameObject.SetActive(false);
        pauseBox.parent.gameObject.SetActive(false);
        completeBox.parent.gameObject.SetActive(false);
        overBox.parent.gameObject.SetActive(false);
        winBox.parent.gameObject.SetActive(false);

        pCanvas = SavePrefab(canvas, "Canvas");
    }

    // ---------------- Wiring the Canvas instance to the Game Manager in a scene ----------------

    static TextMeshProUGUI FindText(GameObject canvas, string path)
    {
        Transform t = canvas.transform.Find(path);
        if (t == null) { Debug.LogError("[Spears] UI path not found: " + path); return null; }
        return t.GetComponent<TextMeshProUGUI>();
    }

    static GameObject FindObject(GameObject canvas, string path)
    {
        Transform t = canvas.transform.Find(path);
        if (t == null) { Debug.LogError("[Spears] UI path not found: " + path); return null; }
        return t.gameObject;
    }

    static void Hook(GameObject canvas, string path, UnityAction action)
    {
        Button button = FindObject(canvas, path).GetComponent<Button>();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        PrefabUtility.RecordPrefabInstancePropertyModifications(button);
    }

    static void WireGameManager(GameManager gm, GameObject canvas)
    {
        Set(gm, "scoreText", FindText(canvas, "HUD/Score Panel/Score Text"));
        Set(gm, "gemText", FindText(canvas, "HUD/Score Panel/Gem Text"));
        Set(gm, "healthText", FindText(canvas, "HUD/Health Panel/Health Text"));
        Object[] icons = new Object[5];
        for (int i = 0; i < icons.Length; i++)
            icons[i] = FindObject(canvas, "HUD/Health Panel/Health Icons/Health Icon " + (i + 1)).GetComponent<Image>();
        Set(gm, "healthIcons", icons);
        Set(gm, "levelText", FindText(canvas, "HUD/Level Panel/Level Text"));
        Set(gm, "timerText", FindText(canvas, "HUD/Level Panel/Timer Text"));
        Set(gm, "dashText", FindText(canvas, "HUD/Dash Panel/Dash Text"));
        Set(gm, "bannerBox", FindObject(canvas, "HUD/Banner Box"));
        Set(gm, "bannerText", FindText(canvas, "HUD/Banner Box/Banner Text"));
        Set(gm, "hintBox", FindObject(canvas, "HUD/Hint Box"));
        Set(gm, "hintText", FindText(canvas, "HUD/Hint Box/Hint Text"));

        Set(gm, "pauseScreen", FindObject(canvas, "Pause Screen"));
        Set(gm, "levelCompleteScreen", FindObject(canvas, "Level Complete Screen"));
        Set(gm, "levelCompleteText", FindText(canvas, "Level Complete Screen/Box/Body Text"));
        Set(gm, "gameOverScreen", FindObject(canvas, "Game Over Screen"));
        Set(gm, "gameOverText", FindText(canvas, "Game Over Screen/Box/Body Text"));
        Set(gm, "winScreen", FindObject(canvas, "Win Screen"));
        Set(gm, "winText", FindText(canvas, "Win Screen/Box/Body Text"));

        Hook(canvas, "Pause Screen/Box/Resume Button", gm.PauseGame);
        Hook(canvas, "Pause Screen/Box/Menu Button", gm.LoadMainMenu);
        Hook(canvas, "Level Complete Screen/Box/Continue Button", gm.LoadNextLevel);
        Hook(canvas, "Game Over Screen/Box/Restart Button", gm.RestartGame);
        Hook(canvas, "Game Over Screen/Box/Menu Button", gm.LoadMainMenu);
        Hook(canvas, "Win Screen/Box/Restart Button", gm.RestartGame);
        Hook(canvas, "Win Screen/Box/Menu Button", gm.LoadMainMenu);
    }

    static void CreateEventSystem(Transform parent)
    {
        GameObject es = new GameObject("EventSystem");
        es.transform.SetParent(parent, false);
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    static void BuildMenuCanvas(Transform parent)
    {
        GameObject canvas = NewCanvas("Canvas");
        canvas.transform.SetParent(parent, false);
        MenuUIHandler menu = canvas.AddComponent<MenuUIHandler>();
        Transform root = canvas.transform;

        RectTransform shade = UIRect("Left Shade", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(980f, 1400f));
        UIImage(shade, new Color(0.04f, 0.05f, 0.09f, 0.82f));

        UIText("Title Text", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -70f), new Vector2(820f, 190f),
            "SPEARS", 170, TextAlignmentOptions.Left, Accent, true);

        UIText("How To Play Text", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(820f, 400f),
            "GOAL\nReach the golden pad at the end of all three courses before you run out of health.\n\n" +
            "CONTROLS\nWASD / Arrows  -  move\nMouse  -  aim          Left click / E  -  throw spear\n" +
            "Space  -  jump          Left Shift  -  dash\nEsc  -  pause\n\n" +
            "Spears smash crates and boulders and trigger targets to open gates.\nRed things hurt. Gems are points.",
            28, TextAlignmentOptions.TopLeft, Color.white);

        RectTransform buttons = UIRect("Buttons", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 110f), new Vector2(720f, 80f));
        UIButton("Start Button", buttons, new Vector2(-190f, 0f), "PLAY  (Enter)", new Color(0.15f, 0.65f, 0.3f), menu.StartNew);
        UIButton("Exit Button", buttons, new Vector2(190f, 0f), "QUIT", new Color(0.35f, 0.37f, 0.45f), menu.Exit);

        UIText("Credits Text", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 30f), new Vector2(900f, 34f),
            "CS 458 Project 1   |   Spear model by Quaternius (CC0)   |   Music & SFX synthesized for this project",
            20, TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.7f));
    }
}
