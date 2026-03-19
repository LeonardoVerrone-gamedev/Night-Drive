using UnityEngine;

public class SkyboxManager : MonoBehaviour {
    public RoadManager road;
    public MeshRenderer skyRenderer;
    public float skySpeed = 0.05f;

    private float skyOffset = 0;

    void Update() {
        float curveEffect = road.trackCurvature * (road.speed / 100f);
        skyOffset += curveEffect * skySpeed * Time.deltaTime;

        skyRenderer.material.mainTextureOffset = new Vector2(skyOffset, 0);
    }
}