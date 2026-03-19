using UnityEngine;

public class StalkerController : MonoBehaviour {
    public RoadManager road;
    private SpriteRenderer sr;

    [Header("Identidade Visual")]
    public Color stalkerColor = Color.white;

    [Header("Sprites - Visão Traseira")]
    public Sprite[] rearStraight;
    public Sprite[] rearLeftMild, rearLeftHard;
    public Sprite[] rearRightMild, rearRightHard;

    [Header("Sprites - Visão Dianteira")]
    public Sprite[] frontStraight;
    public Sprite[] frontLeftMild, frontLeftHard;
    public Sprite[] frontRightMild, frontRightHard;

    [Header("IA Predatória")]
    public float pursuitSpeed = 125f;  
    public float rammingForce = 12.0f; 
    public float catchUpAcceleration = 20f;

    [Header("Mecânica de Fuga")]
    public float escapeDistance = 60f; 
    public bool isRecovering = false;
    private float recoveryTimer = 0f;

    public float enemyDistance;
    private float enemyX = 0f;
    private float lateralVelocity;
    public float currentSpeed;
    private float lastX;
    private float animTimer;
    private int animFrame;

    [Header("Game Over Logic")]
    private float offRoadTimer = 0f;
    public bool isGameOver = false;

    public SpriteRenderer mirrorSpriteRenderer;
    float min_time_offroad_to_gameOver = 3f;

    public float minPursuitSpeed = 40f;

    float teleportThreshold = 100f;

    private float smoothedMoveDir;
    private float moveDirVelocity;

    void Start() {
        sr = GetComponent<SpriteRenderer>();
        sr.color = stalkerColor;
        enemyDistance = road.GetTotalDistance() - 40f; 
        
        if(mirrorSpriteRenderer != null) {
            mirrorSpriteRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }
    }

    void Update() {
        if (isGameOver) return;

        float relativeDist = enemyDistance - road.GetTotalDistance();

        // 1. LÓGICA DE TELEPORT
        if (relativeDist < -teleportThreshold) {
            enemyDistance = road.GetTotalDistance() - 60f;
            currentSpeed = road.speed; 
            isRecovering = false;
        }

        // 2. CONTROLE DE VELOCIDADE
        if (isRecovering) {
            // Se o player fugiu, ele cansa por um tempo
            float recoveryTarget = Mathf.Max(road.speed * 0.9f, minPursuitSpeed);
            currentSpeed = Mathf.MoveTowards(currentSpeed, recoveryTarget, 10f * Time.deltaTime);

            if (relativeDist > -20f) isRecovering = false;
        } 
        else {
            if (relativeDist < -5f) {
                // ESTÁ ATRÁS: Acelera proporcionalmente à distância (quanto mais longe, mais rápido)
                // O "+ 15f" garante que ele sempre seja mais rápido que o player até encostar
                float distFactor = Mathf.Clamp(Mathf.Abs(relativeDist) / 50f, 1f, 2f);
                float target = road.speed + (20f * distFactor);
                currentSpeed = Mathf.MoveTowards(currentSpeed, target, catchUpAcceleration * Time.deltaTime);
            } 
            else if (relativeDist >= -5f && relativeDist <= 5f) {
                // ESTÁ LADO A LADO: Tenta manter mais ou menos a velocidade para o duelo durar
                float targetSpeed = Random.Range(road.speed - 3f, road.speed + 2.75f);
                
                float safeTarget = Mathf.Max(targetSpeed, minPursuitSpeed);
                currentSpeed = Mathf.Lerp(currentSpeed, safeTarget, Time.deltaTime * 5f);
            }
            else if(relativeDist > 5){
                // ULTRAPASSOU: Desacelera levemente para dar chance ao player de bater nele
                currentSpeed = Mathf.Lerp(currentSpeed, road.speed - 5f, Time.deltaTime * 1.5f);
            }
        }

        // 3. MECÂNICA DE FUGA (Trigger)
        if (relativeDist < -escapeDistance && !isRecovering) {
            isRecovering = true;
        }

        // --- MOVIMENTAÇÃO LATERAL ---
        enemyDistance += currentSpeed * Time.deltaTime;
        lastX = enemyX;

        float targetX = road.playerX;
        // Se ele estiver na frente, ele tenta bloquear suavemente o player
        if (relativeDist > 0) targetX = road.playerX * 0.5f;

        // Suavização da resposta lateral para não parecer "colado magneticamente"
        float steerSmooth = (Mathf.Abs(relativeDist) < 10f) ? 0.15f : 0.08f;
        enemyX = Mathf.SmoothDamp(enemyX, targetX, ref lateralVelocity, steerSmooth);

        UpdateAnimationCycle();

        if (Mathf.Abs(relativeDist) < .75f) { 
            if (Mathf.Abs(enemyX - road.playerX) < 0.4f) {
                HandleAggressiveCollision(relativeDist);
            }
        }

        CheckPlayerOffRoad();
        UpdateVisuals(relativeDist);
    }

    void UpdateAnimationCycle() {
        animTimer += Time.deltaTime * 12f * (currentSpeed / 100f);
        if (animTimer > 1f) {
            animFrame++;
            animTimer = 0;
        }
    }

    Sprite GetCorrectSprite(float moveDir, bool isRear) {
        Sprite[] group;
        float absMove = Mathf.Abs(moveDir);

        if (moveDir < -0.05f) {
            group = (absMove > 0.3f) ? (isRear ? rearLeftHard : frontLeftHard) : (isRear ? rearLeftMild : frontLeftMild);
        } else if (moveDir > 0.05f) {
            group = (absMove > 0.3f) ? (isRear ? rearRightHard : frontRightHard) : (isRear ? rearRightMild : frontRightMild);
        } else {
            group = isRear ? rearStraight : frontStraight;
        }

        if (group == null || group.Length == 0) return null;
        return group[animFrame % group.Length];
    }

    void HandleAggressiveCollision(float relDist) {
        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        bool isFrontal = false;

        if (relDist < 0) {
            road.speed += 3f;
            road.playerX += Random.Range(-0.2f, 0.2f); 
        } else {
            float pushDir = road.playerX > enemyX ? rammingForce : -rammingForce;
            road.playerX += pushDir * Time.deltaTime;
            road.speed = Mathf.MoveTowards(road.speed, road.speed * 0.5f, Time.deltaTime * 10f);
            isFrontal = true;
        }

        if (pc != null) pc.TriggerImpact(0.3f, true, isFrontal);
    }

    void CheckPlayerOffRoad() {
        if (Mathf.Abs(road.playerX) >= 1.25f) {
            offRoadTimer += Time.deltaTime;
            if(offRoadTimer >= 0.5f) {
                min_time_offroad_to_gameOver -= 0.5f;
            }
            if (offRoadTimer >= min_time_offroad_to_gameOver) {
                isGameOver = true;
                Debug.LogError("GAME OVER: VOCÊ FOI JOGADO PARA FORA!");
            }
        } else {
            offRoadTimer = 0f;
        }
    }

    void UpdateVisuals(float relativeDist) {
        float rawMoveDir = (enemyX - lastX) / Time.deltaTime;

        // Suaviza a direção para evitar que o sprite mude por qualquer micro-oscilação
        // 0.1f é o tempo de resposta. Aumente se ainda houver jitter.
        smoothedMoveDir = Mathf.SmoothDamp(smoothedMoveDir, rawMoveDir, ref moveDirVelocity, 0.1f);

        if (relativeDist > 0 && relativeDist < 149) {
            sr.enabled = true;
            sr.sprite = GetCorrectSprite(smoothedMoveDir, true);
            RenderIn3D(relativeDist);
        } else {
            sr.enabled = false;
        }

        if (relativeDist < 0 && relativeDist > -120) {
            if (mirrorSpriteRenderer != null) {
                mirrorSpriteRenderer.enabled = true;
                mirrorSpriteRenderer.sprite = GetCorrectSprite(smoothedMoveDir, false);
                
                float absDist = Mathf.Abs(relativeDist);
                float z = absDist / 120f;
                float scale = 1.0f / (1.0f + z * 10.0f);
                float mirrorX = (enemyX - road.playerX) * -10f * scale;
                float mirrorY = 3.2f + (z * 2.0f); 

                mirrorSpriteRenderer.transform.position = new Vector3(mirrorX, mirrorY, 0);
                
                mirrorSpriteRenderer.transform.localScale = new Vector3(scale * 2.2f, scale * 2.2f, 1);
                mirrorSpriteRenderer.sortingOrder = 8999 + (100 - (int)absDist);
                mirrorSpriteRenderer.color = Color.white; 
            }
        } else if (mirrorSpriteRenderer != null) {
            mirrorSpriteRenderer.enabled = false;
        }
    }

    void RenderIn3D(float relDist) {
        float z = relDist / 149f;
        float scale = 1.0f / (1.0f + z * 8.0f);
        int i = Mathf.Clamp(Mathf.FloorToInt(relDist), 0, 148);
        Vector3 segmentPos = road.GetSegmentPosition(i);

        transform.localPosition = new Vector3(segmentPos.x + (enemyX * 13f * scale), segmentPos.y + (0.2f * scale), 0);
        transform.localScale = Vector3.one * scale * 4.8f;
        sr.sortingOrder = ((250 - i) * 10) + 5;

        Color foggedColor = Color.Lerp(stalkerColor, road.fogColor, Mathf.Pow(z, road.fogDensity));
    
        // GARANTIA DE OPACIDADE NA PISTA:
        foggedColor.a = 1.0f;
        sr.color = foggedColor;
    }

    public void GiveBashBoost() {
        if (isGameOver) return;

        float relativeDist = enemyDistance - road.GetTotalDistance();

        // Condição: Estar atrás (distância negativa) e afastado (mais de 50 unidades)
        if (relativeDist < -50f) {
            // Dá um salto imediato na distância e aumenta a velocidade atual
            enemyDistance += 15f; 
            //currentSpeed += 30f; 
            
            // Se estava em modo de recuperação (cansado), o erro do player dá energia a ele
            if (isRecovering) {
                isRecovering = false;
            }
        }
    }
}