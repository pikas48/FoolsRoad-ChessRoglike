using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private GameObject pauseMenuRoot;   // The whole PauseMenu panel
    [SerializeField] private Button defaultSelected;      // Optional: first-selected button (Resume)

    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isOpen;
    private float prevTimeScale = 1f;

    void Awake()
    {
        if (pauseMenuRoot) pauseMenuRoot.SetActive(false);
        isOpen = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            ToggleMenu();
    }

    public void ToggleMenu()
    {
        if (isOpen) CloseMenu();
        else OpenMenu();
    }

    public void OpenMenu()
    {
        if (isOpen) return;
        isOpen = true;

        prevTimeScale = Time.timeScale;
        Time.timeScale = 0f; // pause game

        if (pauseMenuRoot) pauseMenuRoot.SetActive(true);

        // Optional: lock cursor & focus a button for keyboard/controller navigation
        if (defaultSelected)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(defaultSelected.gameObject);
        }
    }

    public void CloseMenu()
    {
        if (!isOpen) return;
        isOpen = false;

        if (pauseMenuRoot) pauseMenuRoot.SetActive(false);

        Time.timeScale = prevTimeScale; // unpause
        EventSystem.current?.SetSelectedGameObject(null);
    }

    // Hook these to your buttons:
    public void OnResume() => CloseMenu();

    public void OnMainMenu()
    {
        // Ensure time is restored before leaving
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void OnQuit()
    {
        // Restore then quit
        Time.timeScale = 1f;
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }
}
