using UnityEngine;

public class FakeSpark : MonoBehaviour {
    private SpriteRenderer sr;
    public Sprite[] sparkFrames;
    public float fps = 15f;
    private float timer;
    private int index;

    private Color baseColor;

    void Awake() {
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color; // Salva a cor original (ex: amarelo/branco)
    }

    void OnEnable() {
        index = 0;
        timer = 0;
        
        // Reset da opacidade inicial (10%)
        UpdateAlpha(0.1f);

        if (sparkFrames.Length > 0) sr.sprite = sparkFrames[0];
        sr.sortingOrder = 8000;
        transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
    }

    void Update() {
        timer += Time.deltaTime;

        // --- LÓGICA DE OPACIDADE BASEADA NO PROGRESSO ---
        // Calculamos o progresso da animação de 0.0 a 1.0
        float totalFrames = sparkFrames.Length;
        if (totalFrames > 0) {
            float progress = index / totalFrames;
            float targetAlpha = 1.0f;

            if (progress <= 0.05f) {
                // Primeiros 5%: Sobe de 10% (0.1) para 100% (1.0)
                targetAlpha = Mathf.Lerp(0.1f, 1.0f, progress / 0.05f);
            } 
            else if (progress >= 0.5f) {
                // A partir de 50%: Desce de 100% (1.0) para 0% (0.0)
                targetAlpha = Mathf.Lerp(1.0f, 0.0f, (progress - 0.5f) / 0.5f);
            }

            UpdateAlpha(targetAlpha);
        }

        // --- LÓGICA DE TROCA DE FRAME ---
        if (timer >= 1f / fps) {
            timer = 0;
            index++;
            if (index < sparkFrames.Length) {
                sr.sprite = sparkFrames[index];
            } else {
                gameObject.SetActive(false); 
            }
        }
    }

    void UpdateAlpha(float a) {
        baseColor.a = a;
        sr.color = baseColor;
    }
}