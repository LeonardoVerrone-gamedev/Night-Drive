using UnityEngine;

public class FinalObjectController : MonoBehaviour {
    public RoadManager road;
    private SpriteRenderer sr;

    [Header("Configurações do Fim")]
    public float targetDistance = 13500f; // O ponto exato da vitória
    public float visibilityRange = 1000f; // A que distância ela surge no horizonte
    public float cabinX = 0f;             // 0 é no meio da estrada

    void Start() {
        sr = GetComponent<SpriteRenderer>();
        sr.enabled = false; // Começa invisível
    }

    void Update() {
        float playerDist = road.GetTotalDistance();
        float relativeDist = targetDistance - playerDist;

        // Só renderiza se o player estiver nos últimos 1000 metros
        if (relativeDist > 0 && relativeDist < visibilityRange) {
            sr.enabled = true;
            RenderCabin(relativeDist);
        } else if (relativeDist <= 0) {
            // Player chegou ou passou da cabana
            sr.enabled = true;
            RenderCabin(0); 
        } else {
            sr.enabled = false;
        }
    }

    void RenderCabin(float relDist) {
        // z vai de 0 (perto) a 1 (longe/horizonte)
        float z = Mathf.Clamp01(relDist / visibilityRange);
        
        // Curva de escala para perspectiva
        float scale = 1.0f / (1.0f + z * 15.0f); 

        int segmentIdx = Mathf.Clamp(Mathf.FloorToInt(relDist), 0, 148);
        Vector3 worldPos = road.GetSegmentPosition(segmentIdx);
        
        // Cálculo de X e Y na tela
        float screenX = worldPos.x + (cabinX * 15f * scale);
        float parentY = transform.parent != null ? transform.parent.position.y : 0;
      
        float screenY = (worldPos.y + (0.1f * scale)) - parentY; 

        transform.localPosition = new Vector3(screenX, screenY, 0);
        transform.localScale = new Vector3(scale * 5f, scale * 5f, 1); 

        sr.sortingOrder = 8000 - (int)(z * 100);

        // Neblina
        float fogPower = Mathf.Pow(z, road.fogDensity);
        sr.color = Color.Lerp(Color.white, road.fogColor, fogPower);
    }
}