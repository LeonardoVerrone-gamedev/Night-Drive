using UnityEngine;
using static UnityEngine.InputSystem.InputAction;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerController : MonoBehaviour {
    public RoadManager road;
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private SpriteRenderer rain_sr;
    [SerializeField] private SpriteRenderer crackedGlass_sr;

    [Header("Sprites de Animação")]
    public Sprite[] framesStraight; 
    public Sprite[] framesLeftMild, framesLeftMedium, framesLeftHard;
    public Sprite[] framesRightMild, framesRightMedium, framesRightHard;

    [Header("Configurações de Sensação")]
    public float steeringSmoothTime = 0.5f; 
    public float animationFpsBase = 10f; 
    
     private float currentSteerAmount = 0f;
    private float animationTimer;
    private int currentAnimationFrame;

    [Header("Configurações MP4/4")]
    public float maxSpeed = 100f;
    public float accel = 25f;
    public float steerForce = 2.0f;
    public float offRoadDamping = 0.4f;

    private float fixedY = -3.7f; 
    private float impactShake = 0f;

    private bool skidSoundHasBeenPlayed = false;
    public AudioSource skidSource;
    public AudioSource motorSource;
    public AudioSource startEngineSuccesAudio;
    public AudioSource startEngineFailAudio;
    public AudioSource hitAudio;

    public AudioClip[] crashClips;

    [Header("Configurações de Áudio")]
    public float minPitch = 0.8f; // Som do motor parado
    public float maxPitch = 2.5f;

    bool hasAttemptedRestart;

    [Header("Efeitos de Impacto")]
    public GameObject sparkPrefab;

    private Vector2 moveInput;
    private bool isGasPressed;

    [Header("Mecânica de Instabilidade")]
    private float tractionLossTimer = 0f;
    private float tractionInstability = 0f;

    bool hasAttemptedOnce = false;

    bool _gameOver = false;

    public Sprite[] crackedGlassSprites;
    private Coroutine glassCoroutine;

    public float maxSpriteRoll = 2f;

    void Start() {
        sr.sortingOrder = 9000; 
        crackedGlass_sr.sortingOrder = sr.sortingOrder -1;
        rain_sr.sortingOrder = sr.sortingOrder - 2;
    }

    void Update() {
        HandleMovement();
        HandleMotorAudio();
        HandleSteeringLogic();
        AnimateCar();
        ApplyFinalPosition();
        HandleVibrationLogic();
    }

    public void OnMove(InputAction.CallbackContext context) {
        moveInput = context.ReadValue<Vector2>();
    }

    public void OnGas(InputAction.CallbackContext context) {
        isGasPressed = context.ReadValueAsButton();

       // if(context.canceled && _gameOver)
       // {
            //GameManager.Instance.GO_TO_GameOver(false);
       // }
    }

    void HandleMovement() {
        float inputX = moveInput.x;
        bool gas = isGasPressed;

        float absX = Mathf.Abs(road.playerX);
        bool isOnZebra = absX > 1.0f && absX <= 1.15f;
        bool isOnDirtyRoad = absX > 1.15f && absX < 1.4f;
        bool isCrashed = absX >= 1.4f;
        bool gameOver = false;

        StalkerController stalker = Object.FindFirstObjectByType<StalkerController>();
        if (stalker != null){
            gameOver = stalker.isGameOver;
        }

        _gameOver = gameOver;

        // --- 1. LÓGICA DO SOM DE SKID (DERRAPAGEM) ---
        // Toca se estiver fora da pista OU fazendo curva brusca em alta velocidade
        bool shouldSkid = (isOnDirtyRoad || isCrashed || (Mathf.Abs(inputX) > 0.8f && road.speed > maxSpeed * 0.7f));
        
        if (shouldSkid && road.speed > 5f) {
            if (!skidSource.isPlaying) skidSource.Play();
            // Opcional: aumentar volume/pitch do skid conforme a velocidade
            skidSource.pitch = Mathf.Lerp(0.9f, 1.2f, road.speed / maxSpeed);
        } else {
            if (skidSource.isPlaying) skidSource.Stop();
        }

        // --- 2. LÓGICA DE IGNIÇÃO (SUCESSO/FALHA) ---
        if (gas && road.speed < 1f && (isOnDirtyRoad || isCrashed)) {
            if (!hasAttemptedRestart) {
                hasAttemptedRestart = true;
                
                // Verifica o Game Over no Stalker
                if (gameOver) {
                    if (startEngineFailAudio != null) startEngineFailAudio.Play();
                    Invoke("OnGameOver", 3f);
                    if(hasAttemptedOnce) OnGameOver();
                    hasAttemptedOnce = true;
                } else {
                    if (startEngineSuccesAudio != null) startEngineSuccesAudio.Play();
                }
            }
        }

        if (!gas || road.speed > 5f) hasAttemptedRestart = false;

        if(gameOver)
        { 
            road.speed = 0;
            road.playerX = road.playerX;
        }else
        {
            // --- 3. FÍSICA E MOVIMENTAÇÃO ---
            if (isCrashed) {
                if (road.speed > 10f) TriggerImpact(0.4f, false, true);
                road.speed = 0;
                road.playerX = road.playerX > 0 ? 1.39f : -1.39f;
            } else if (gas) {
                float damping = isOnZebra ? 0.8f : (isOnDirtyRoad ? offRoadDamping : 1.0f);
                road.speed = Mathf.MoveTowards(road.speed, maxSpeed * damping, accel * Time.deltaTime);
            } else {
                road.speed = Mathf.MoveTowards(road.speed, 0, accel * 0.5f * Time.deltaTime);
            }

            if (road.speed > 1f) {
                // 1. Calculamos o valor base
                float finalSteer = inputX * steerForce;

                // 2. Aplicamos a instabilidade se o timer estiver ativo
                if (tractionLossTimer > 0) {
                    float wobble = Mathf.Sin(Time.time * 15f) * tractionInstability;
                    finalSteer += wobble;
                    
                    tractionLossTimer -= Time.deltaTime;
                    tractionInstability = Mathf.Lerp(tractionInstability, 0, Time.deltaTime * 2f);

                    if (!skidSource.isPlaying) skidSource.Play();
                }

                // 3. Aplicamos o movimento final (UMA ÚNICA VEZ)
                road.playerX += finalSteer * Time.deltaTime;

                float targetCarRoll = 0f;

                // Usamos o currentSteerAmount porque ele já tem o smoothing do steeringSmoothTime
                if (road.speed > 1f && Mathf.Abs(currentSteerAmount) > 0.01f) {
                    targetCarRoll = -currentSteerAmount * maxSpriteRoll; 
                }

                // Cálculo suave de rotação
                float currentZ = sr.transform.localRotation.eulerAngles.z;
                if (currentZ > 180) currentZ -= 360; 

                // 5f é a velocidade da "suspensão" voltando ao lugar
                float lerpedRoll = Mathf.Lerp(currentZ, targetCarRoll, Time.deltaTime * 40f);
                Quaternion finalRot = Quaternion.Euler(0f, 0f, lerpedRoll);

                sr.transform.localRotation = finalRot;
                crackedGlass_sr.transform.localRotation = finalRot;
                rain_sr.transform.localRotation = finalRot;
                
                // 4. Curvatura da pista
                road.playerX -= (road.trackCurvature * road.speed * 0.006f) * Time.deltaTime;
            }
            else 
            {
                // Se o carro parar, volta o roll para zero gradualmente
                sr.transform.localRotation = Quaternion.Slerp(sr.transform.localRotation, Quaternion.identity, Time.deltaTime * 2f);
            }
        }
    }

    void OnGameOver()
    {
        GameManager.Instance.GO_TO_GameOver(false);
    }

    void HandleMotorAudio() {
        if (motorSource == null) return;
        float speedPercent = road.speed / maxSpeed;
        motorSource.pitch = Mathf.Lerp(minPitch, maxPitch, speedPercent);
        motorSource.volume = Mathf.Lerp(0.5f, 1.0f, speedPercent);
    }

    public void PlaySkkidingSound()
    {
        skidSource.Play();
    }

    void StopSkidSound()
    {
        skidSource.Stop();
    }

    void HandleSteeringLogic() 
    {
        currentSteerAmount = Mathf.MoveTowards(currentSteerAmount, moveInput.x, (1f / steeringSmoothTime) * Time.deltaTime);
    }

    void AnimateCar() {
        Sprite[] activeGroup = framesStraight;
        float absSteer = Mathf.Abs(currentSteerAmount);

        if (currentSteerAmount < -0.1f) {
            if (absSteer < 0.4f) activeGroup = framesLeftMild;
            else if (absSteer < 0.7f) activeGroup = framesLeftMedium;
            else activeGroup = framesLeftHard;
        } 
        else if (currentSteerAmount > 0.1f) {
            if (absSteer < 0.4f) activeGroup = framesRightMild;
            else if (absSteer < 0.7f) activeGroup = framesRightMedium;
            else activeGroup = framesRightHard;
        }

        if (road.speed > 1f && activeGroup.Length > 0) {
            float speedPercent = road.speed / maxSpeed;
            animationTimer += Time.deltaTime * animationFpsBase * (0.5f + speedPercent);
            
            if (animationTimer > 1f) {
                currentAnimationFrame = (currentAnimationFrame + 1) % activeGroup.Length;
                animationTimer = 0;
            }
        }

        if (activeGroup != null && activeGroup.Length > 0) {
            sr.sprite = activeGroup[Mathf.Clamp(currentAnimationFrame, 0, activeGroup.Length - 1)];
        }
    }

    void ApplyFinalPosition() {
        float shakeX = 0;
        float rumbleY = 0;

        if (road.speed > 5) {
            float speedFactor = (road.speed / maxSpeed);
            shakeX = Random.Range(-0.008f, 0.008f) * speedFactor;

            float absX = Mathf.Abs(road.playerX);
            if (absX > 1.0f && absX < 1.4f) {
                float intensity = absX > 1.15f ? 0.005f : 0.002f;
                rumbleY = Random.Range(-intensity, intensity);
            }
        }

        if (impactShake > 0) {
            shakeX += Random.Range(-impactShake, impactShake);
            rumbleY += Random.Range(-impactShake, impactShake);
            impactShake = Mathf.MoveTowards(impactShake, 0, Time.deltaTime * 25f);
        }

        transform.localPosition = new Vector3(shakeX, fixedY + rumbleY, 0);
    }

    public void TriggerImpact(float intensity, bool isStalker, bool isFrontal) {
        impactShake = intensity;

        hitAudio.clip = crashClips[Random.Range(0, crashClips.Length)];
        if(!hitAudio.isPlaying) hitAudio.Play();

        if (isFrontal)
        {
            if (glassCoroutine != null) StopCoroutine(glassCoroutine);
            glassCoroutine = StartCoroutine(FadeCrackedGlass(2.5f));
        }

        if (SparkPool.Instance != null && isFrontal) {
            Vector3 randomOffset = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.2f, 0.5f), 0);
            SparkPool.Instance.SpawnSpark(transform.position + randomOffset);
        }

        if (isStalker){ 
            road.TriggerFlash();
            tractionLossTimer = 1.5f; 
            tractionInstability = intensity * 2f;
        }else {
            // Se NÃO foi o stalker que causou o impacto
            // Avisamos o Stalker para aproveitar a oportunidade
            StalkerController stalker = Object.FindFirstObjectByType<StalkerController>();
            if (stalker != null) {
                stalker.GiveBashBoost();
            }
        }
    }

    void HandleVibrationLogic() {
        if (Gamepad.current == null) return;

        float lowFreq = 0f;
        float highFreq = 0f;

        float absX = Mathf.Abs(road.playerX);
        float speedPerc = road.speed / maxSpeed;

        // 1. Vibração constante do motor (sutil)
        highFreq = speedPerc * 0.1f;

        // 2. Zebra (vibração rápida/aguda)
        if (absX > 1.0f && absX <= 1.15f && road.speed > 10f) {
            highFreq = 0.4f;
        }

        // 3. Fora da estrada (vibração pesada/grossa)
        if (absX > 1.15f && road.speed > 10f) {
            lowFreq = 0.3f;
        }

        // 4. Impactos (Shake)
        if (impactShake > 0.05f) {
            lowFreq = Mathf.Clamp01(lowFreq + impactShake);
            highFreq = Mathf.Clamp01(highFreq + impactShake);
        }

        HandleVibration(lowFreq, highFreq);
    }

    void HandleVibration(float low, float high) {
        if (Gamepad.current != null) {
            Gamepad.current.SetMotorSpeeds(low, high);
        }
    }

    // Certifique-se de desligar a vibração ao fechar o jogo ou desativar o script
    void OnDisable() {
        HandleVibration(0, 0);
    }

    IEnumerator FadeCrackedGlass(float duration) {
        // 1. Escolhe uma textura aleatória da array
        if (crackedGlassSprites.Length > 0) {
            crackedGlass_sr.sprite = crackedGlassSprites[Random.Range(0, crackedGlassSprites.Length)];
        }

        // 2. Aparece de uma vez (Opacidade 100%)
        Color c = crackedGlass_sr.color;
        c.a = .75f;
        crackedGlass_sr.color = c;

        // 3. Espera um curtíssimo tempo antes de começar o fade (opcional, para dar impacto)
        yield return new WaitForSeconds(0.1f);

        if (_gameOver)
        {
            StopCoroutine(glassCoroutine);
        }

        // 4. Fade Out gradual
        float elapsed = 0f;
        while (elapsed < duration) {
            if (_gameOver)
            {
                StopCoroutine(glassCoroutine);
            }

            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(.75f, 0f, elapsed / duration);
            crackedGlass_sr.color = c;
            yield return null;
        }

        // Garante que sumiu totalmente
        c.a = 0f;
        crackedGlass_sr.color = c;
    }
}