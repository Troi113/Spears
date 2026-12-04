using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Handles the buttons on the title screen
public class MenuUIHandler : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Time.timeScale = 1;
    }

    // Update is called once per frame
    void Update()
    {
        // Enter also starts the game
        if (Input.GetKeyDown(KeyCode.Return))
        {
            StartNew();
        }
    }

    public void StartNew()
    {
        MainManager.Instance.NewGame();
        SceneManager.LoadScene("Level1");
    }

    public void Exit()
    {
#if UNITY_EDITOR
        EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
