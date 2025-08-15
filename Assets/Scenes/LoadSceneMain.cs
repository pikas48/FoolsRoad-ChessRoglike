using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadSceneMain : MonoBehaviour
{
    public void LoadScene2()
    {
        SceneManager.LoadScene(2); // Loads the scene with build index 1
    }
}
