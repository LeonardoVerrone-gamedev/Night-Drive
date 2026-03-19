using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class CutsceneManager : MonoBehaviour
{
    public VideoPlayer player;
    public VideoClip clip;

    float videoDuration;
    public string sceneToLoadAfter;

    void Start()
    {
        if (clip != null)
        {
            player.clip = clip;
            videoDuration = (float)clip.length + 1.5f; 
            player.Play();
            
            Invoke(nameof(LoadSceneAfterVideoClip), videoDuration);
        }
        else
        {
            LoadSceneAfterVideoClip();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            SkipCutscene();
        }
    }

    void SkipCutscene()
    {
        CancelInvoke(nameof(LoadSceneAfterVideoClip));
        LoadSceneAfterVideoClip();
    }

    void LoadSceneAfterVideoClip()
    {
        SceneManager.LoadScene(sceneToLoadAfter);
    }
}