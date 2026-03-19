using UnityEngine;

public class MirrorManager : MonoBehaviour {
    public RoadManager road;
    
    [Header("Sprites do Espelho")]
    public Sprite chaoClaro;
    public Sprite chaoEscuro;
    public GameObject segmentPrefab;

    private GameObject[] mirrorSegments;
    private SpriteRenderer[] mirrorRenderers;
    private int mirrorSegmentCount = 40; 

    void Start() {
        mirrorSegments = new GameObject[mirrorSegmentCount];
        mirrorRenderers = new SpriteRenderer[mirrorSegmentCount];

        for (int i = 0; i < mirrorSegmentCount; i++) {

            mirrorSegments[i] = Instantiate(segmentPrefab, transform);
            mirrorRenderers[i] = mirrorSegments[i].GetComponent<SpriteRenderer>();
            
            mirrorRenderers[i].maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            
            mirrorRenderers[i].sortingOrder = 500 + i; 
        }
    }

    void Update() {
        RenderMirror();
    }

    void RenderMirror() {
        float playerDist = road.GetTotalDistance();
        float currentCurve = road.trackCurvature;
        
        float dx = 0;
        float accCurve = 0;

        for (int i = 0; i < mirrorSegmentCount; i++) {
            float z = (float)i / mirrorSegmentCount;
            float scale = 1.0f / (1.0f + z * 10.0f); 

            accCurve += -currentCurve * z;
            dx += accCurve;

            float xPos = (dx + road.playerX * 12) * scale;
            
            float yPos = (z * 2.0f); 
            mirrorSegments[i].transform.localPosition = new Vector3(xPos, yPos, 0);
            
            mirrorSegments[i].transform.localScale = new Vector3(scale * 20f, scale * 10f, 1);

            bool isDark = (int)((playerDist - i) / 5f) % 2 == 0;
            mirrorRenderers[i].sprite = isDark ? chaoEscuro : chaoClaro;
         
            mirrorRenderers[i].color = Color.Lerp(Color.white, Color.gray, z);
        }
    }
}