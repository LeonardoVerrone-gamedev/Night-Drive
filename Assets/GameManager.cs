using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    void OnEnable()
    {
        //SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
       //SceneManager.sceneLoaded -= OnSceneLoaded; 
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this);
        }
        else
        {
            Destroy(this);
        }
    }

    public string startCutsceneSceneName = "CutsceneStart";
    public string gameplayScene = "Gameplay";

    public string titleScreenSceneName = "Title Screen";

    public string gameOverFailCutsceneSceneName = "CutsceneGameOverFail";
    public string gameOverWinCutsceneSceneName = "CutsceneGameOverSuccess";


    public void GO_TO_Start()
    {
        SceneManager.LoadScene(startCutsceneSceneName);
    }

    public void GO_TO_Gameplay()
    {
        SceneManager.LoadScene(gameplayScene);
    }

    public void GO_TO_GameOver(bool win)
    {
        if (!win)
        {
            SceneManager.LoadScene(gameOverFailCutsceneSceneName);
        }
        else
        {
            SceneManager.LoadScene(gameOverWinCutsceneSceneName);
        }
    }

    public void GO_BACK_TO_TITLE()
    {
        SceneManager.LoadScene(titleScreenSceneName);
    }
}
