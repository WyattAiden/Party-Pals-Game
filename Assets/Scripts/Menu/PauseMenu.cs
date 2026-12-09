using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class PauseMenu : MonoBehaviour
{
    [Header("pause menu")]
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private GameObject firstSelectedButton;
    [SerializeField] private GameObject optionsButton;
    private GameObject lastSelectedButton;

    [Header("Options menu")]
    [SerializeField] private GameObject optionsScreen;
    [SerializeField] private GameObject[] pages;
    [SerializeField] private GameObject gameplayTab;

    private bool isPaused;


    void Update()
    {
        if (GameSettings.Players.Count == 0) return;
        Gamepad pad = GameSettings.Players[0].device as Gamepad;

        if (pad !=null && pad.startButton.wasPressedThisFrame)
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }

        }
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        pauseScreen.SetActive(false);
        optionsScreen.SetActive(false);
        PlaytestLogger.Pause("resume");
        if (lastSelectedButton != null)
        {
            EventSystem.current.SetSelectedGameObject(lastSelectedButton);
        }
    }

    private void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        PlaytestLogger.Pause("open");
        pauseScreen.SetActive(true);
        lastSelectedButton = EventSystem.current.currentSelectedGameObject;
        firstSelectedButton.GetComponent<Button>().Select();


    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        PlaytestLogger.Pause("quit");
        LoadSceneByName("StartScreen");
    }

    public void ShowPage(int index)
    {
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].SetActive(i == index);
        }
        
    }

    public void OpenOptions()
    {
        pauseScreen.SetActive(false);
        optionsScreen.SetActive(true);
        ShowPage(0);
        gameplayTab.SetActive(true);
        EventSystem.current.SetSelectedGameObject(gameplayTab);
    }

    public void CloseOptions()
    {
        optionsScreen.SetActive(false);
        gameplayTab.SetActive(false);
        pauseScreen.SetActive(true);
        EventSystem.current.SetSelectedGameObject(optionsButton);
    }
    public void LoadSceneByName(string sceneName)
    {
        if (sceneName != "StartScreen") PlaytestLogger.Pause("load " + sceneName);
        SceneManager.LoadScene(sceneName);
    }
}
