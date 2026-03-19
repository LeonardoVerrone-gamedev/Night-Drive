using UnityEngine;

public class EnemyController : MonoBehaviour {
    public RoadManager road;
    private SpriteRenderer sr;

    [Header("Identidade")]
    public string pilotName = "Prost";
    public Color carColor = Color.red;

    [Header("Sprites - Visão Traseira (Pista)")]
    public Sprite[] rearStraight;
    public Sprite[] rearLeftMild, rearLeftHard;
    public Sprite[] rearRightMild, rearRightHard;

    [Header("Sprites - Visão Dianteira (Retrovisor)")]
    public Sprite[] frontStraight;
    public Sprite[] frontLeftMild, frontLeftHard;
    public Sprite[] frontRightMild, frontRightHard;

    [Header("Performance")]
    public float topSpeed = 98f; 
    public float currentSpeed;
    public float enemyDistance;       
    public float enemyX = 0f;       

    [Header("IA de Bloqueio")]
    public float zigzagAmplitude = 0.2f; 
    public float maxBlockWidth = 0.6f; 
    public float awarenessRange = 40f;
    private float lateralVelocity;

    private float animTimer;
    private int animFrame;
    private float lastX; 

    public SpriteRenderer mirrorSpriteRenderer;

    private float personalOffset;
    private float rubberBandMultiplier;

    [Header("Áudio")]
    public AudioSource overtakeSource; // Arraste o AudioSource aqui no Inspector
    private bool hasOvertaken = false; // Flag para tocar o som apenas uma vez

    void Start() {
        sr = GetComponent<SpriteRenderer>();
        currentSpeed = topSpeed;
        sr.color = carColor;
        if(mirrorSpriteRenderer != null)
            mirrorSpriteRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        personalOffset = Random.Range(-15f, 15f); 
     rubberBandMultiplier = Random.Range(1.1f, 1.4f);
    }

    void Update() {
        float relativeDist = enemyDistance - road.GetTotalDistance();

        if (relativeDist > 0 && !hasOvertaken) {
            // Só toca se ele estiver perto o suficiente para ser ouvido (ex: dentro de 50 unidades)
            if (relativeDist < 50f && overtakeSource != null) {
                overtakeSource.Play();
            }
            hasOvertaken = true; // Marca que já ultrapassou
        }

        // Reseta a flag se o player conseguir ultrapassar o inimigo de volta
        if (relativeDist < -5f) {
            hasOvertaken = false;
        }

       if (relativeDist > 250 + personalOffset) { 
            currentSpeed = Mathf.Lerp(currentSpeed, road.speed * 0.75f, Time.deltaTime * 0.5f);
        } 
        else if (relativeDist < -200 + personalOffset) { 
            currentSpeed = Mathf.Lerp(currentSpeed, road.speed * rubberBandMultiplier, Time.deltaTime * 0.5f);
        } 
        else {
            float personalizedTopSpeed = topSpeed + (personalOffset * 0.1f);
            currentSpeed = Mathf.MoveTowards(currentSpeed, personalizedTopSpeed, 10f * Time.deltaTime);
        }
        
        enemyDistance += currentSpeed * Time.deltaTime;

        lastX = enemyX;
        if (relativeDist > 0 && relativeDist < awarenessRange) {
            float targetX = Mathf.Clamp(road.playerX, -maxBlockWidth, maxBlockWidth);
            enemyX = Mathf.SmoothDamp(enemyX, targetX, ref lateralVelocity, 0.8f); 
        } else {
            float idleZigZag = Mathf.Sin(Time.time + enemyDistance * 0.05f) * zigzagAmplitude;
            enemyX = Mathf.SmoothDamp(enemyX, idleZigZag, ref lateralVelocity, 2.0f);
        }

        UpdateAnimationCycle();

        if (Mathf.Abs(relativeDist) < .5f) {
            if (Mathf.Abs(enemyX - road.playerX) < 0.5f) {
                ResolveCollision(relativeDist);
            }
        }

        if (relativeDist > -5 && relativeDist < 149) {
            sr.enabled = true;
            float moveDir = (enemyX - lastX) / Time.deltaTime;
            sr.sprite = GetCorrectSprite(moveDir, true);
            RenderIn3D(relativeDist);
        } else {
            sr.enabled = false;
        }

        float relDistMirror = enemyDistance - road.GetTotalDistance();
        if (relDistMirror < 0 && relDistMirror > -100) {
            mirrorSpriteRenderer.enabled = true;
            
            float moveDir = (enemyX - lastX) / Time.deltaTime;
            mirrorSpriteRenderer.sprite = GetCorrectSprite(moveDir, false);

            float absDist = Mathf.Abs(relDistMirror);
            float z = absDist / 100f;
            float scale = 1.0f / (1.0f + z * 10.0f);
            float mirrorX = (enemyX - road.playerX) * -10f * scale;
            float mirrorY = 3.2f + (z * 2.0f);

            mirrorSpriteRenderer.transform.position = new Vector3(mirrorX, mirrorY, 0);
            mirrorSpriteRenderer.transform.localScale = new Vector3(scale * 2f, scale * 2f, 1);
            mirrorSpriteRenderer.sortingOrder = 8998 + (100 - (int)absDist);
        } else {
            mirrorSpriteRenderer.enabled = false;
        }
    }

    void UpdateAnimationCycle() {
        animTimer += Time.deltaTime * 10f * (currentSpeed / topSpeed);
        if (animTimer > 1f) {
            animFrame++;
            animTimer = 0;
        }
    }

    Sprite GetCorrectSprite(float moveDir, bool isRear) {
        Sprite[] group;
        float absMove = Mathf.Abs(moveDir);

        if (moveDir < -0.05f) {
            group = (absMove > 0.2f) ? (isRear ? rearLeftHard : frontLeftHard) : (isRear ? rearLeftMild : frontLeftMild);
        } else if (moveDir > 0.05f) {
            group = (absMove > 0.2f) ? (isRear ? rearRightHard : frontRightHard) : (isRear ? rearRightMild : frontRightMild);
        } else {
            group = isRear ? rearStraight : frontStraight;
        }

        if (group == null || group.Length == 0) return null;
        return group[animFrame % group.Length];
    }

    void ResolveCollision(float relDist) {
        bool isFrontal = false;

        if (relDist > 0) {
            road.speed *= 0.6f;
            currentSpeed += 10f;
            isFrontal = true;
        } else {
            road.speed *= 0.9f;
            enemyDistance -= 2f;
            road.playerX += (road.playerX > enemyX ? 0.1f : -0.1f);
        }

        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.TriggerImpact(0.1f, false, isFrontal);
    }

    void RenderIn3D(float relDist) {
        int i = Mathf.Clamp(Mathf.FloorToInt(relDist), 0, 148);
        float z = relDist / 149f; 
        float scale = 1.0f / (1.0f + z * 8.0f);
        Vector3 segmentPos = road.GetSegmentPosition(i);
        float screenX = segmentPos.x + (enemyX * 13f * scale); 
        float screenY = segmentPos.y + (0.15f * scale); 

        transform.localPosition = new Vector3(screenX, screenY, 0);
        transform.localScale = new Vector3(scale * 3.5f, scale * 3.5f, 1);
        sr.sortingOrder = ((250 - i) * 10) + 25;

        float fogPower = Mathf.Pow(z, road.fogDensity); 
        Color foggedColor = Color.Lerp(carColor, road.fogColor, fogPower);
        
        // GARANTIA DE OPACIDADE: Força o Alpha em 1
        foggedColor.a = 1.0f; 
        sr.color = foggedColor;
    }
}