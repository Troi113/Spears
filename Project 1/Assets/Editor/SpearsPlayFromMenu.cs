using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Makes the Play button always start from the MainMenu scene, no matter which scene is open
/// (the scene you were editing is restored when you stop). Toggle it under
/// Spears > Play From Main Menu if you want to test a level directly.
/// </summary>
[InitializeOnLoad]
public static class SpearsPlayFromMenu
{
    const string MenuPath = "Spears/Play From Main Menu";
    const string PrefKey = "Spears.PlayFromMainMenu";
    const string MenuScene = "Assets/Scenes/MainMenu.unity";

    static SpearsPlayFromMenu()
    {
        EditorApplication.delayCall += Apply;
    }

    static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    public static void Apply()
    {
        SceneAsset menu = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene) : null;
        EditorSceneManager.playModeStartScene = menu;
    }

    [MenuItem(MenuPath, priority = 50)]
    static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}
