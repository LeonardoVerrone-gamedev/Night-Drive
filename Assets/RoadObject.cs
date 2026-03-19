using UnityEngine;

public class RoadObject : MonoBehaviour {
    public float relativeX; 
    public int segmentIndex;
    public SpriteRenderer sr;

    void Awake() {
        sr = GetComponent<SpriteRenderer>();
    }
}