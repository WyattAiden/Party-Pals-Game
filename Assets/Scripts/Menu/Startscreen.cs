using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


public class Startscreen : MonoBehaviour
{
    private void RegisterPlayer()
    {
        Gamepad pad = Gamepad.current;

        if (pad == null)
        {

            return;
        }

        GameSettings.Players.Clear();
        GameSettings.ResetMatch();
        GameSettings.AddPlayer("Gamepad", pad);
    }




    // Load scene by its exact string name
    public void LoadSceneByName(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // Or load scene by build index number
    public void LoadSceneByIndex(int sceneIndex)
    {
        SceneManager.LoadScene(sceneIndex);
    }


    public void PressStart()
    {
        RegisterPlayer();
        LoadSceneByName("PlayerReady");

    }

    public void PressOptions()
    {
        RegisterPlayer();
        LoadSceneByName("Settings");
    }
}





