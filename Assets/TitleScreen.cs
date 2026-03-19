using UnityEngine;

public class TitleScreen : MonoBehaviour
{
    public void OnStartButton()
    {
        GameManager.Instance.GO_TO_Start();
    }
}