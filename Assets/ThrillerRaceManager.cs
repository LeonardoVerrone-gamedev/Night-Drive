using UnityEngine;
using System.Collections.Generic;

public class ThrillerRaceManager : MonoBehaviour {
    public RoadManager road;
    
    [Header("Tráfego Civil")]
    public GameObject enemyPrefab;
    public int numberOfEnemies = 5;
    public float respawnDistanceBehind = -150f; // Quando o inimigo sumir do retrovisor
    public float spawnDistanceAhead = 800f;    // Onde ele reaparece na frente

    [Header("O Perseguidor (Thriller)")]
    public GameObject stalkerPrefab;

    private List<EnemyController> activeEnemies = new List<EnemyController>();

    void Start() {
        for (int i = 0; i < numberOfEnemies; i++) {
            GameObject enemyObj = Instantiate(enemyPrefab);
            EnemyController controller = enemyObj.GetComponent<EnemyController>();
            
            controller.road = road;
            // Distribui os inimigos inicialmente
            controller.enemyDistance = 300 + (i * 200) + Random.Range(0, 100); 
            controller.enemyX = Random.Range(-0.8f, 0.8f);
            
            controller.topSpeed = 55f + Random.Range(0, 15f); 
            controller.carColor = new Color(0.3f, 0.3f, 0.3f); // Carros civis escuros/fantasmagóricos
            
            activeEnemies.Add(controller);
        }

        if (stalkerPrefab != null) {
            GameObject stalkerObj = Instantiate(stalkerPrefab);
            StalkerController stalker = stalkerObj.GetComponent<StalkerController>();
            stalker.road = road;
        }
    }

    void Update() {
        HandleEnemyRespawn();
    }

    void HandleEnemyRespawn() {
        float playerDist = road.GetTotalDistance();

        foreach (EnemyController enemy in activeEnemies) {
            float relativeDist = enemy.enemyDistance - playerDist;

            // Se o inimigo estiver muito atrás (fora da visão do retrovisor)
            if (relativeDist < respawnDistanceBehind) {
                TeleportEnemyAhead(enemy, playerDist);
            }
        }
    }

    void TeleportEnemyAhead(EnemyController enemy, float playerDist) {
        // Teleporta para uma distância à frente do jogador
        // Adicionamos um Random para não parecer que eles surgem em fila indiana
        enemy.enemyDistance = playerDist + spawnDistanceAhead + Random.Range(0, 200f);
        
        // Sorteia uma nova posição X (faixa da pista)
        enemy.enemyX = Random.Range(-0.8f, 0.8f);
        
        // Opcional: Dar uma leve variada na velocidade para o tráfego não ser estático
        enemy.currentSpeed = enemy.topSpeed + Random.Range(-5f, 5f);
        
        // Debug para você acompanhar o ciclo no editor
        // Debug.Log($"Inimigo {enemy.name} reciclado para a frente!");
    }
}