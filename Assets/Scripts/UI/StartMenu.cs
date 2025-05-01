using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StartMenu : MonoBehaviour
{
    // Name or build-index of your gameplay scene
    [SerializeField] string gameSceneName = "GameScene";

    // Called by Play button //
    public void PlayGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    // Called by Quit button
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
