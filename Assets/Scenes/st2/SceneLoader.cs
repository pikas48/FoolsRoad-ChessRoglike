using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    public Button buttonLoadScene1;
    public Button buttonLoadScene2;
    public Button buttonLoadScene3;

    void Start()
    {
        buttonLoadScene1.onClick.AddListener(() => LoadScene("st2"));
        buttonLoadScene2.onClick.AddListener(() => LoadScene("Main x2 size"));
        buttonLoadScene3.onClick.AddListener(() => LoadScene("test1"));
    }

    void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}
