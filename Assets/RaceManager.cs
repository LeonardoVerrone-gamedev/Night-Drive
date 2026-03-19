using UnityEngine;
using System.Collections.Generic;

public class RaceManager : MonoBehaviour {
    public RoadManager road;
    public GameObject enemyPrefab;
    public int numberOfEnemies = 5;

    void Start() {
        for (int i = 0; i < numberOfEnemies; i++) {
            GameObject enemy = Instantiate(enemyPrefab);
            EnemyController controller = enemy.GetComponent<EnemyController>();
            
            controller.road = road;

            controller.enemyDistance = 200 + (i * 150) + Random.Range(0, 50); 
            
            controller.enemyX = Random.Range(-0.7f, 0.7f);
            
            controller.topSpeed = 85f + (i * 5f) + Random.Range(-2f, 2f);
            
            controller.carColor = Color.HSVToRGB((float)i / numberOfEnemies, 0.8f, 0.9f);
        }
    }
}