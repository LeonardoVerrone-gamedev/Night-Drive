using System.Collections.Generic;
using UnityEngine;

public class SparkPool : MonoBehaviour {
    public static SparkPool Instance; // Singleton simples para fácil acesso
    public GameObject sparkPrefab;
    public int poolSize = 10;
    
    private List<GameObject> pool = new List<GameObject>();

    void Awake() {
        Instance = this;
        // Pré-carrega o pool
        for (int i = 0; i < poolSize; i++) {
            GameObject obj = Instantiate(sparkPrefab, transform);
            obj.SetActive(false);
            pool.Add(obj);
        }
    }

    public void SpawnSpark(Vector3 position) {
        foreach (GameObject spark in pool) {
            if (!spark.activeInHierarchy) {
                spark.transform.position = position;
                spark.SetActive(true);
                return;
            }
        }
    }
}