using UnityEngine;

public class TreeSprite: MonoBehaviour
{
    public Sprite[] sprites;
    public SpriteRenderer sr;

    void Start()
    {
        sr.sprite = sprites[Random.Range(0, sprites.Length)];
    }
}