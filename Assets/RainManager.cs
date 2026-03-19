using UnityEngine;
using System.Collections.Generic;

public class RainManager : MonoBehaviour {
    public RoadManager road;
    public Sprite rainSprite;
    public int maxDrops = 200;
    
    private List<RainDrop> drops = new List<RainDrop>();

    class RainDrop {
        public GameObject obj;
        public float x, y, z; 
        public SpriteRenderer sr;
    }

    void Start() {
        for (int i = 0; i < maxDrops; i++) {
            GameObject go = new GameObject("Drop");
            go.transform.SetParent(transform);
            
            RainDrop d = new RainDrop {
                obj = go,
                sr = go.AddComponent<SpriteRenderer>(),
                z = Random.Range(5f, 50f), 
                x = Random.Range(-20f, 20f),
                y = Random.Range(-10f, 20f)
            };
            
            d.sr.sprite = rainSprite;
            d.sr.color = new Color(0.7f, 0.8f, 1f, 0.5f); 
            drops.Add(d);
        }
    }

    void Update() {
        float fallSpeed = 20f + (road.speed * 0.2f);
        float forwardSpeed = road.speed * 0.5f;

        foreach (var d in drops) {
            d.z -= forwardSpeed * Time.deltaTime; 
            d.y -= fallSpeed * Time.deltaTime;

            if (d.z < 1f || d.y < -15f) {
                d.z = Random.Range(40f, 60f);
                d.x = Random.Range(-25f, 25f);
                d.y = Random.Range(10f, 25f);
            }
            float scale = 1.0f / d.z; 
            
            float curveOffset = road.trackCurvature * (d.z * 0.5f);

            float screenX = (d.x - curveOffset) * scale * 30f;
            float screenY = d.y * scale * 30f;

            d.obj.transform.localPosition = new Vector3(screenX, screenY, 0);

            float sizeBase = scale * 15f; 
            d.obj.transform.localScale = new Vector3(sizeBase * 5f, sizeBase * 10f, 1);
            
            float alpha = Mathf.Clamp01(1.0f - (d.z / 60f));
            Color c = d.sr.color;
            c.a = alpha * 0.6f;
            d.sr.color = c;
        }
    }
}