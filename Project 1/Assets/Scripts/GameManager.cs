using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Controls one level: score, health, UI, pausing, winning and losing
public class GameManager : MonoBehaviour
{
    public int levelNumber = 1;
    public string levelName = "Training Grounds";
    public string nextSceneName; // leave empty on the last level

    public bool isGameActive;
    public Vector3 respawnPosition;

    // HUD
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI gemText;
    public TextMeshProUGUI healthText;
    public Image[] healthIcons;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI dashText;
    public GameObject bannerBox;
    public TextMeshProUGUI bannerText;
    public GameObject hintBox;
    public TextMeshProUGUI hintText;

    // Screens
    public GameObject pauseScreen;
    public GameObject levelCompleteScreen;
    public TextMeshProUGUI levelCompleteText;
    public GameObject gameOverScreen;
    public TextMeshProUGUI gameOverText;
    public GameObject winScreen;
    public TextMeshProUGUI winText;

    // Audio
    public AudioClip levelCompleteSound;
    public AudioClip winSound;
    public AudioClip gameOverSound;

    public Color healthFullColor = new Color(0.95f, 0.2f, 0.3f);
    public Color healthEmptyColor = new Color(0.2f, 0.2f, 0.25f);
    public int timeBonus = 500;
    public float nextLevelDelay = 4.0f;

    private AudioSource gameAudio;
    private float levelTime;
    private int gemsCollected;
    private int gemsTotal;
    private bool isPaused;
    private bool isLevelComplete;

    // Start is called before the first frame update
    void Start()
    {
        gameAudio = GetComponent<AudioSource>();
        Time.timeScale = 1;
        isGameActive = true;

        gemsTotal = GameObject.FindGameObjectsWithTag("Gem").Length;
        respawnPosition = GameObject.Find("Player").transform.position;

        levelText.text = "LEVEL " + levelNumber + " - " + levelName.ToUpper();
        UpdateScore(0);
        UpdateHealth(0);
        UpdateGems();
        UpdateDash(true);
        StartCoroutine(ShowBannerRoutine("LEVEL " + levelNumber + "\n" + levelName, 2.5f));
    }

    // Update is called once per frame
    void Update()
    {
        if (isGameActive)
        {
            levelTime += Time.deltaTime;
            int seconds = Mathf.FloorToInt(levelTime);
            timerText.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }

        if (Input.GetKeyDown(KeyCode.Escape) && (isGameActive || isPaused))
        {
            PauseGame();
        }

        if (Input.GetKeyDown(KeyCode.Return))
        {
            if (isLevelComplete)
            {
                LoadNextLevel();
            }
            else if (gameOverScreen.activeSelf || winScreen.activeSelf)
            {
                RestartGame();
            }
        }
    }

    // Add points and refresh the score text
    public void UpdateScore(int scoreToAdd)
    {
        MainManager.Instance.score += scoreToAdd;
        scoreText.text = "SCORE  " + MainManager.Instance.score.ToString("00000");
    }

    // Change health (negative = damage) and refresh the health UI
    public void UpdateHealth(int healthToAdd)
    {
        MainManager manager = MainManager.Instance;
        manager.health = Mathf.Clamp(manager.health + healthToAdd, 0, manager.maxHealth);

        healthText.text = "HEALTH  " + manager.health + " / " + manager.maxHealth;
        for (int i = 0; i < healthIcons.Length; i++)
        {
            if (i < manager.health)
            {
                healthIcons[i].color = healthFullColor;
            }
            else
            {
                healthIcons[i].color = healthEmptyColor;
            }
        }

        if (manager.health <= 0 && isGameActive)
        {
            GameOver();
        }
    }

    public void CollectGem(int pointValue)
    {
        gemsCollected++;
        UpdateGems();
        UpdateScore(pointValue);
    }

    void UpdateGems()
    {
        gemText.text = "GEMS  " + gemsCollected + " / " + gemsTotal;
    }

    public void UpdateDash(bool isReady)
    {
        if (isReady)
        {
            dashText.text = "DASH  READY";
        }
        else
        {
            dashText.text = "DASH  ...";
        }
    }

    public void SetCheckpoint(Vector3 position)
    {
        respawnPosition = position;
        StartCoroutine(ShowBannerRoutine("CHECKPOINT", 1.2f));
    }

    public void ShowHint(string message, float duration)
    {
        StopCoroutine("ShowHintRoutine");
        hintText.text = message;
        StartCoroutine("ShowHintRoutine", duration);
    }

    IEnumerator ShowHintRoutine(float duration)
    {
        hintBox.SetActive(true);
        yield return new WaitForSeconds(duration);
        hintBox.SetActive(false);
    }

    IEnumerator ShowBannerRoutine(string message, float duration)
    {
        bannerText.text = message;
        bannerBox.SetActive(true);
        yield return new WaitForSeconds(duration);
        bannerBox.SetActive(false);
    }

    // Called by the player when the goal is reached
    public void LevelComplete()
    {
        if (!isGameActive)
        {
            return;
        }

        isGameActive = false;
        hintBox.SetActive(false);

        // Faster runs earn a bigger bonus
        int bonus = Mathf.Max(0, timeBonus - Mathf.RoundToInt(levelTime * 5));
        UpdateScore(bonus);

        if (nextSceneName == "")
        {
            // Last level finished - the player wins
            winText.text = "You conquered all three courses!\n\nTime bonus  +" + bonus
                + "\nFinal score  " + MainManager.Instance.score
                + "\nHealth left  " + MainManager.Instance.health + " / " + MainManager.Instance.maxHealth;
            winScreen.SetActive(true);
            gameAudio.PlayOneShot(winSound, 1.0f);
        }
        else
        {
            isLevelComplete = true;
            levelCompleteText.text = "Gems  " + gemsCollected + " / " + gemsTotal
                + "\nTime bonus  +" + bonus
                + "\nScore  " + MainManager.Instance.score
                + "\n\nNext level starting...";
            levelCompleteScreen.SetActive(true);
            gameAudio.PlayOneShot(levelCompleteSound, 1.0f);
            StartCoroutine(NextLevelCountdownRoutine());
        }
    }

    IEnumerator NextLevelCountdownRoutine()
    {
        yield return new WaitForSeconds(nextLevelDelay);
        LoadNextLevel();
    }

    public void GameOver()
    {
        isGameActive = false;
        hintBox.SetActive(false);
        gameOverText.text = "You ran out of health.\n\nFinal score  " + MainManager.Instance.score;
        gameOverScreen.SetActive(true);

        // Stop the background music and play the lose sound
        Camera.main.GetComponent<AudioSource>().Stop();
        gameAudio.PlayOneShot(gameOverSound, 1.0f);
    }

    public void PauseGame()
    {
        isPaused = !isPaused;
        isGameActive = !isPaused;
        pauseScreen.SetActive(isPaused);

        if (isPaused)
        {
            Time.timeScale = 0;
        }
        else
        {
            Time.timeScale = 1;
        }
    }

    public void LoadNextLevel()
    {
        SceneManager.LoadScene(nextSceneName);
    }

    // Start over from level 1 with the score and health reset
    public void RestartGame()
    {
        MainManager.Instance.NewGame();
        SceneManager.LoadScene("Level1");
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
