using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class RoadManager : MonoBehaviour {
    public Sprite spriteBranco, spriteVermelho, chaoClaro, chaoEscuro, spriteParede;
    public GameObject segmentPrefab;
    public Color fogColor = new Color(0.1f, 0.1f, 0.2f);
    public int rumbleLength = 6;
    public List<TrackSection> circuit = new List<TrackSection>();

    [Range(0.1f, 5.0f)] public float fogDensity = 2.5f;
    
    [Header("Objetos de Cenário")]
    public GameObject treePrefab;
    public int objectFrequency = 10;
    [SerializeField] private List<RoadObject> roadObjects = new List<RoadObject>();

    [Header("Estado Global")]
    public float speed = 0;
    public float playerX = 0;
    public float trackCurvature, trackElevation;

    private GameObject[] segments, floorSegments, leftWalls, rightWalls;
    private SpriteRenderer[] renderers, floorRenderers, leftWallRenders, rightWallRenders;
    private int segmentCount = 149;
    private float totalDistance = 0;
    private float currentCurve, currentElevation;

    [Header("Placas")]
    public GameObject signPrefab;
    public Sprite spriteSetaEsquerda, spriteSetaDireita, spriteAtencao;

    float wallHeight = 2f;

    [Header("Sistema de Tempestade")]
    public float lightningIntensity = 0f;
    private float nextLightningTime;
    private bool isLightningActive = false;

    [Header("Vento")]
    public float windSpeed = 2f;
    public float windIntensity = 3f;

    public AudioSource thunderSound;

    private bool hasWon = false;
    private float circuitLength = 13500f;

    public float remainingDistance;
    public TextMeshProUGUI remainingText;

    void Start() {
        circuit = new List<TrackSection>() {
            new TrackSection { name = "Largada", length = 400, curve = 0, elevation = 0 },
            new TrackSection { name = "Sainte-Devote", length = 200, curve = 0.8f, elevation = 0.2f },
            new TrackSection { name = "Beau Rivage", length = 600, curve = -0.1f, elevation = 0.6f },
            new TrackSection { name = "Massenet", length = 400, curve = -0.6f, elevation = 0.2f },
            new TrackSection { name = "Mirabeau", length = 300, curve = 0.7f, elevation = -0.2f },
            new TrackSection { name = "Hairpin", length = 200, curve = 1.5f, elevation = -0.3f },
            new TrackSection { name = "Portier", length = 300, curve = 0.8f, elevation = -0.2f },
            new TrackSection { name = "Tunel", length = 800, curve = 0.2f, elevation = 0.15f },
            new TrackSection { name = "Chicane", length = 200, curve = -1.0f, elevation = 0.15f },
            new TrackSection { name = "Tabac", length = 300, curve = -0.7f, elevation = 0.15f },
            new TrackSection { name = "Piscine", length = 400, curve = 0.9f, elevation = 0.15f },
            new TrackSection { name = "Rascasse", length = 300, curve = 1.2f, elevation = 0.15f },
            new TrackSection { name = "Noghes", length = 200, curve = 0.5f, elevation = 0.1f },
            new TrackSection { name = "Final", length = 200, curve = 0, elevation = 0.15f }
        };

        SetupCircuitData();
        CreatePools();
        SpawnDecorations();
    }

    void SetupCircuitData() {
        circuit = new List<TrackSection>() {
            // SETOR 1: A Fuga Inicial (3500 unidades)
            new TrackSection { name = "The Gate", length = 1000, curve = 0, elevation = 0 },
            new TrackSection { name = "Cold Mist", length = 800, curve = 0.3f, elevation = 0.1f },
            new TrackSection { name = "Whispering Pines", length = 1200, curve = -0.4f, elevation = 0.4f },
            new TrackSection { name = "Dead End Corner", length = 500, curve = 1.2f, elevation = -0.1f },

            // SETOR 2: O Desfiladeiro (4000 unidades)
            new TrackSection { name = "Shadow Straight", length = 1500, curve = 0, elevation = 0.2f },
            new TrackSection { name = "The Descent", length = 1000, curve = -0.2f, elevation = -0.3f },
            new TrackSection { name = "Hairpin of Souls", length = 500, curve = 1.5f, elevation = -0.2f },
            new TrackSection { name = "Broken Bridge", length = 1000, curve = 0.1f, elevation = 0.6f },

            // SETOR 3: O Labirinto Final (6000 unidades)
            new TrackSection { name = "Forgotten Tunnel", length = 2000, curve = 0.2f, elevation = 0 },
            new TrackSection { name = "Panic Chicane", length = 600, curve = -1.0f, elevation = 0.2f },
            new TrackSection { name = "Cemetery Road", length = 1400, curve = 0.6f, elevation = -0.1f },
            new TrackSection { name = "Final Sprint", length = 1800, curve = 0, elevation = 0.1f },
            new TrackSection { name = "The Light", length = 200, curve = 0, elevation = 0 } 
        };
        // SOMA TOTAL: 1000+800+1200+500 + 1500+1000+500+1000 + 2000+600+1400+1800+200 = 13500
    }

    void CreatePools() {
        segments = new GameObject[segmentCount * 2];
        renderers = new SpriteRenderer[segmentCount * 2];
        floorSegments = new GameObject[segmentCount * 2];
        floorRenderers = new SpriteRenderer[segmentCount * 2];
        leftWalls = new GameObject[segmentCount * 2];
        leftWallRenders = new SpriteRenderer[segmentCount * 2];
        rightWalls = new GameObject[segmentCount * 2];
        rightWallRenders = new SpriteRenderer[segmentCount * 2];

        for (int i = 0; i < segmentCount * 2; i++) {
            segments[i] = Instantiate(segmentPrefab, transform);
            renderers[i] = segments[i].GetComponent<SpriteRenderer>();
            renderers[i].sortingOrder = (segmentCount - (i / 2)) * 10;

            floorSegments[i] = Instantiate(segmentPrefab, transform);
            floorRenderers[i] = floorSegments[i].GetComponent<SpriteRenderer>();
            floorRenderers[i].sortingOrder = renderers[i].sortingOrder - 1;

            leftWalls[i] = Instantiate(segmentPrefab, transform);
            leftWallRenders[i] = leftWalls[i].GetComponent<SpriteRenderer>();
            leftWallRenders[i].sprite = spriteParede;
            leftWallRenders[i].sortingOrder = renderers[i].sortingOrder + 1;

            rightWalls[i] = Instantiate(segmentPrefab, transform);
            rightWallRenders[i] = rightWalls[i].GetComponent<SpriteRenderer>();
            rightWallRenders[i].sprite = spriteParede;
            rightWallRenders[i].sortingOrder = renderers[i].sortingOrder + 1;
        }
    }

    void SpawnDecorations() {
        float currentTrackDist = 0;

        foreach (var section in circuit) {
            if (Mathf.Abs(section.curve) > 0.5f) {
                CreateSign(currentTrackDist - 20, section.curve > 0 ? spriteSetaDireita : spriteSetaEsquerda);
            }

            else if (Mathf.Abs(section.elevation) > 0.4f) {
                CreateSign(currentTrackDist - 15, spriteAtencao);
            }

            currentTrackDist += section.length;
        }

        for (int i = 0; i < 4800; i += objectFrequency) {
            GameObject obj = Instantiate(treePrefab, transform);
            RoadObject ro = obj.AddComponent<RoadObject>();
            ro.segmentIndex = i;
            ro.relativeX = (Random.value > 0.5f) ? 3.5f : -3.5f;
            roadObjects.Add(ro);
        }
    }

    void CreateSign(float atDistance, Sprite visual) {
        int targetIndex = (int)(atDistance + 4800) % 4800;
        
        GameObject obj = Instantiate(signPrefab, transform);
        RoadObject ro = obj.AddComponent<RoadObject>();
        ro.segmentIndex = targetIndex;
        ro.sr.sprite = visual;
        
        ro.relativeX = -2.8f; 
        roadObjects.Add(ro);
    }

    void Update() {
        if (hasWon) return; // Para o jogo se venceu

        totalDistance += speed * Time.deltaTime;

        remainingDistance = circuitLength - totalDistance;

        // VERIFICAÇÃO DE VITÓRIA
        if (totalDistance >= circuitLength) {
            totalDistance = circuitLength;
            speed = 0;
            hasWon = true;
            GameManager.Instance.GO_TO_GameOver(true); 
        }

        UpdateTrackPhysics();
        
        if (Time.time > nextLightningTime) {
            StartCoroutine(ThunderFlash());
            nextLightningTime = Time.time + Random.Range(5f, 15f);
        }

        RenderRoad();

        UpdateRemainingDistance();
    }

    void UpdateRemainingDistance()
    {
        remainingText.text = $"Distancia restante: {remainingDistance}m";
    }

    public void TriggerFlash()
    {
        ThunderFlash();
    }

    System.Collections.IEnumerator ThunderFlash() {
        thunderSound.Play();
        isLightningActive = true;
        lightningIntensity = 1.1f;
        yield return new WaitForSeconds(0.1f);
        lightningIntensity = 0f;
        yield return new WaitForSeconds(0.05f);
        lightningIntensity = 0.7f;
        yield return new WaitForSeconds(0.15f);
        lightningIntensity = 0f;
        isLightningActive = false;
    }

    void UpdateTrackPhysics() {
        float d = 0;
        float targetCurve = 0, targetElevation = 0;
        foreach (var section in circuit) {
            d += section.length;
            if (totalDistance % 4800 < d) {
                targetCurve = section.curve;
                targetElevation = section.elevation;
                break;
            }
        }
        currentCurve = Mathf.Lerp(currentCurve, targetCurve, Time.deltaTime * 2);
        currentElevation = Mathf.Lerp(currentElevation, targetElevation, Time.deltaTime * 2);
        trackCurvature = currentCurve;
        trackElevation = currentElevation;
    }

    void RenderRoad() {
        float dx = 0, dy = 0;
        float accCurve = 0, accElevation = 0;
        
        float scale0 = 1.0f / (1.0f + 0 * 8.0f);
        float lastX = (0 - playerX * 12) * scale0;
        float lastY = -4.2f;
        float lastScale = scale0;

        foreach (var ro in roadObjects) ro.gameObject.SetActive(false);

        for (int i = 0; i < segmentCount; i++) {
            float z = (float)i / segmentCount;
            float scale = 1.0f / (1.0f + z * 8.0f);

            accCurve += currentCurve * z;
            dx += accCurve;
            accElevation += currentElevation * z;
            dy += accElevation;

            float xPos = (dx - playerX * 12) * scale;
            float yPos = -4.2f + (i * 0.055f * scale) + (dy * scale);
            
            int mainIdx = i * 2;
            int fillerIdx = i * 2 + 1;

            float roadW = 3.0f * scale;
            segments[mainIdx].transform.localPosition = new Vector3(xPos, yPos, 0);
            segments[mainIdx].transform.localScale = new Vector3(roadW, 1f, 1);
            floorSegments[mainIdx].transform.localPosition = new Vector3(xPos, yPos, 0);
            floorSegments[mainIdx].transform.localScale = new Vector3(40f * scale, 1f, 1);

            bool isRed = (int)((totalDistance + i) / rumbleLength) % 2 == 0;
            renderers[mainIdx].sprite = isRed ? spriteVermelho : spriteBranco;
            floorRenderers[mainIdx].sprite = isRed ? chaoEscuro : chaoClaro;

            float wallDist = (roadW / 2f) + (0.6f * scale);
            float wallH = wallHeight * scale;
            leftWalls[mainIdx].transform.localPosition = new Vector3(xPos - wallDist, yPos + (wallH / 2f), 0);
            leftWalls[mainIdx].transform.localScale = new Vector3(0.4f * scale, wallH, 1);
            rightWalls[mainIdx].transform.localPosition = new Vector3(xPos + wallDist, yPos + (wallH / 2f), 0);
            rightWalls[mainIdx].transform.localScale = new Vector3(0.4f * scale, wallH, 1);

            int worldSegment = ((int)totalDistance + i) % 4800;
            foreach (var ro in roadObjects) {
                if (ro.segmentIndex == worldSegment) {
                    ro.gameObject.SetActive(true);
                    float objX = xPos + (ro.relativeX * scale * 6.0f);
                    ro.transform.localPosition = new Vector3(objX, yPos, 0);
                    ro.transform.localScale = Vector3.one * scale * 4.0f;
                    ro.sr.sortingOrder = renderers[mainIdx].sortingOrder + 2;

                    float objectZ = (float)i / segmentCount;
                    float objFogPower = Mathf.Pow(objectZ, fogDensity);
                    Color stormBase = new Color(0.4f, 0.4f, 0.4f);
                    ro.sr.color = Color.Lerp(stormBase, fogColor, objFogPower);

                    float individualWind = Mathf.Sin(Time.time * windSpeed + ro.segmentIndex) * windIntensity;
                    ro.transform.localRotation = Quaternion.Euler(0, 0, individualWind);
                }
            }
            if (i > 0) {
                float midY = (yPos + lastY) / 2f;
                float midX = (xPos + lastX) / 2f;
                float midScale = (scale + lastScale) / 2f;
                float gapH = Mathf.Abs(yPos - lastY);
                float midRoadW = 3.0f * midScale;
                float midWallDist = (midRoadW / 2f) + (0.6f * midScale);
                float midWallH = wallHeight * midScale;

                segments[fillerIdx].SetActive(true);
                segments[fillerIdx].transform.localPosition = new Vector3(midX, midY, 0);
                segments[fillerIdx].transform.localScale = new Vector3(midRoadW, gapH * 105f, 1);
                renderers[fillerIdx].sprite = renderers[mainIdx].sprite;
                
                floorSegments[fillerIdx].SetActive(true);
                floorSegments[fillerIdx].transform.localPosition = new Vector3(midX, midY, 0);
                floorSegments[fillerIdx].transform.localScale = new Vector3(40f * midScale, gapH * 105f, 1);
                floorRenderers[fillerIdx].sprite = floorRenderers[mainIdx].sprite;
                
                leftWalls[fillerIdx].SetActive(true);
                leftWalls[fillerIdx].transform.localPosition = new Vector3(midX - midWallDist, midY + (midWallH / 2f), 0);
                leftWalls[fillerIdx].transform.localScale = new Vector3(0.4f * midScale, midWallH + (gapH * 105f), 1);
                
                rightWalls[fillerIdx].SetActive(true);
                rightWalls[fillerIdx].transform.localPosition = new Vector3(midX + midWallDist, midY + (midWallH / 2f), 0);
                rightWalls[fillerIdx].transform.localScale = new Vector3(0.4f * midScale, midWallH + (gapH * 105f), 1);
            } else {
                segments[fillerIdx].SetActive(false);
                floorSegments[fillerIdx].SetActive(false);
                leftWalls[fillerIdx].SetActive(false);
                rightWalls[fillerIdx].SetActive(false);
            }

            float fogPower = Mathf.Pow(z, fogDensity);
            Color baseFogColor = Color.Lerp(Color.white, fogColor, fogPower);

            Color finalColor = baseFogColor;
            if (isLightningActive) {
                finalColor = Color.Lerp(baseFogColor, Color.white, lightningIntensity * (1f - z * 0.5f));
            }
            renderers[mainIdx].color = floorRenderers[mainIdx].color = 
            leftWallRenders[mainIdx].color = rightWallRenders[mainIdx].color = finalColor;

            if (i > 0) {
                renderers[fillerIdx].color = floorRenderers[fillerIdx].color = 
                leftWallRenders[fillerIdx].color = rightWallRenders[fillerIdx].color = finalColor;
            }

            lastY = yPos; lastX = xPos; lastScale = scale;

            
        }
    }
    public float GetTotalDistance() => totalDistance;
    public Vector3 GetSegmentPosition(int index) {
        int idx = Mathf.Clamp(index * 2, 0, segments.Length - 2);
        return segments[idx].transform.localPosition + transform.position;
    }
}

[System.Serializable]
public class TrackSection {
    public string name;
    public float length, curve, elevation; 
}