using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[System.Serializable]
public class WaveData
{
    [Header("Enemy Settings")]
    public GameObject[] enemyPrefabs;
    public int enemyCount;
    public float spawnInterval;
    public int bonusHealth;
}

[System.Serializable]
public class StageData
{
    public string stageName = "Stage 1";

    [Header("Waves ของด่านนี้")]
    public WaveData[] waves;

    [Header("จุดเกิดผี (ต้องอยู่ในโซนของด่านนี้)")]
    public Transform[] spawnPoints;

    [Header("จุดที่ผู้เล่นถูกย้ายกลับมา เมื่อเริ่มด่านนี้ใหม่")]
    public Transform playerStartPoint;

    [Header("ประตูที่จะเปิดเมื่อผ่านด่านนี้ (ด่านสุดท้ายเว้นว่าง)")]
    public DoorController doorToNextStage;
}

public class StageManager : MonoBehaviour
{
    public static StageManager instance;

    [Header("Stages")]
    public StageData[] stages;
    public float stageStartDelay = 2f;   // รอก่อนเริ่ม Wave แรกของแต่ละด่าน
    public float timeBetweenWaves = 3f;

    [Header("Player")]
    public Transform player;
    public Camera playerCamera;          // กล้องที่อยู่ใต้ Player

    [Header("Chances (โอกาส)")]
    public int maxChances = 3;
    public string menuSceneName = "MainMenu"; // ชื่อ Scene หน้าเมนู (ต้องสะกดตรง)
    public float deathPanelDuration = 2f;
    public float gameOverDuration = 3f;

    [Header("Stage Clear / Door")]
    public float stageClearDuration = 2f;
    public float doorCutDelay = 0.3f;    // หน่วงหลังกล้องตัดไปประตู ก่อนประตูเริ่มเปิด
    public float holdAfterDoorOpen = 1f; // ค้างให้เห็นประตูเปิดอีกกี่วินาที ก่อนตัดกลับ

    [Header("UI (ไม่ใส่ก็ได้)")]
    public GameObject stageClearPanel;
    public GameObject deathPanel;
    public TMP_Text deathText;
    public GameObject gameOverPanel;
    public GameObject victoryPanel;
    public TMP_Text statusText;
    public TMP_Text chancesText;

    private int chancesLeft;
    private int currentStage = -1;
    private int enemiesAlive = 0;
    private bool dying = false;
    private bool[] cleared;
    private Coroutine stageRoutine;
    private readonly List<Transform> availablePoints = new List<Transform>();

    void Awake()
    {
        instance = this;
        chancesLeft = maxChances;
        cleared = new bool[stages.Length];

        Show(stageClearPanel, false);
        Show(deathPanel, false);
        Show(gameOverPanel, false);
        Show(victoryPanel, false);
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (playerCamera == null && player != null)
            playerCamera = player.GetComponentInChildren<Camera>();

        UpdateChancesHUD();
        StartStage(0);
    }

    // ---------------- เริ่มด่าน ----------------
    public void StartStage(int index)
    {
        if (index < 0 || index >= stages.Length) return;

        currentStage = index;
        Debug.Log("START " + stages[index].stageName);
        stageRoutine = StartCoroutine(RunStage(index));
    }

    // ถูกเรียกจาก StageTrigger ตอนผู้เล่นเดินเข้าโซนใหม่
    public void TryStartStage(int index)
    {
        if (dying) return;
        if (index != currentStage + 1) return;            // ต้องเป็นด่านถัดไปพอดี
        if (index > 0 && !cleared[index - 1]) return;     // ด่านก่อนหน้าต้องผ่านแล้ว

        StartStage(index);
    }

    IEnumerator RunStage(int index)
    {
        StageData stage = stages[index];

        SetStatus(stage.stageName);
        yield return new WaitForSeconds(stageStartDelay);

        for (int w = 0; w < stage.waves.Length; w++)
        {
            SetStatus(stage.stageName + "  Wave " + (w + 1) + "/" + stage.waves.Length);

            WaveData wave = stage.waves[w];
            PrepareSpawnPoints(stage);

            for (int i = 0; i < wave.enemyCount; i++)
            {
                SpawnEnemy(stage, wave);

                if (i < wave.enemyCount - 1)
                    yield return new WaitForSeconds(wave.spawnInterval);
            }

            // รอจนผีใน Wave นี้ตายหมด
            yield return new WaitUntil(() => enemiesAlive <= 0);

            if (w < stage.waves.Length - 1)
                yield return new WaitForSeconds(timeBetweenWaves);
        }

        yield return StageClearSequence(index);
    }

    void PrepareSpawnPoints(StageData stage)
    {
        availablePoints.Clear();
        availablePoints.AddRange(stage.spawnPoints);
    }

    void SpawnEnemy(StageData stage, WaveData wave)
    {
        if (stage.spawnPoints == null || stage.spawnPoints.Length == 0)
        {
            Debug.LogWarning(stage.stageName + " ไม่มี Spawn Point!");
            return;
        }
        if (wave.enemyPrefabs == null || wave.enemyPrefabs.Length == 0)
        {
            Debug.LogWarning("Wave นี้ไม่มี Enemy Prefab!");
            return;
        }

        if (availablePoints.Count == 0) PrepareSpawnPoints(stage);

        Transform point = availablePoints[Random.Range(0, availablePoints.Count)];
        availablePoints.Remove(point);

        GameObject prefab = wave.enemyPrefabs[Random.Range(0, wave.enemyPrefabs.Length)];

        Vector3 spawnPos = point.position;
        if (NavMesh.SamplePosition(point.position, out NavMeshHit navHit, 3f, NavMesh.AllAreas))
            spawnPos = navHit.position;
        else
            Debug.LogWarning("Spawn point อยู่นอก NavMesh: " + point.name);

        GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
        enemiesAlive++;

        GhostHealth health = enemy.GetComponent<GhostHealth>();
        if (health != null) health.SetBonusHealth(wave.bonusHealth);
    }

    // GhostHealth เรียกตอนผีตาย
    public void EnemyDied()
    {
        enemiesAlive = Mathf.Max(0, enemiesAlive - 1);
    }

    // ---------------- ผ่านด่าน ----------------
    IEnumerator StageClearSequence(int index)
    {
        cleared[index] = true;
        ClearProjectiles(); // กันกระสุนที่ยังลอยอยู่มาโดนตอนผ่านด่าน

        SetStatus(stages[index].stageName + " CLEAR");

        // 1) ขึ้น Stage Clear
        Show(stageClearPanel, true);
        yield return new WaitForSeconds(stageClearDuration);
        Show(stageClearPanel, false);

        // ด่านสุดท้าย
        if (index >= stages.Length - 1)
        {
            Debug.Log("ALL STAGES CLEARED!");
            Show(victoryPanel, true);
            yield break;
        }

        // 2) กล้องตัดไปที่ประตู + ประตูเปิด
        DoorController door = stages[index].doorToNextStage;
        if (door != null)
            yield return DoorCutscene(door);
    }

    IEnumerator DoorCutscene(DoorController door)
    {
        FPSController fps = player != null ? player.GetComponent<FPSController>() : null;
        ParrySystem parry = player != null ? player.GetComponentInChildren<ParrySystem>() : null;

        // ล็อกการควบคุมระหว่างคัตซีน
        if (fps != null) fps.enabled = false;
        if (parry != null) parry.enabled = false;

        bool cut = door.cinematicCamera != null && playerCamera != null;
        if (cut)
        {
            door.cinematicCamera.gameObject.SetActive(true);
            door.cinematicCamera.enabled = true;
            playerCamera.enabled = false;
        }

        yield return new WaitForSeconds(doorCutDelay);
        yield return door.Open();
        yield return new WaitForSeconds(holdAfterDoorOpen);

        if (cut)
        {
            playerCamera.enabled = true;
            door.cinematicCamera.enabled = false;
            door.cinematicCamera.gameObject.SetActive(false);
        }

        if (fps != null) fps.enabled = true;
        if (parry != null) parry.enabled = true;
    }

    // ---------------- ผู้เล่นตาย ----------------
    // PlayerHealth เรียกตอนเลือดหมด
    public void OnPlayerDied()
    {
        if (dying) return;
        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        dying = true;
        chancesLeft--;
        UpdateChancesHUD();
        Time.timeScale = 0f;

        // หมดโอกาส -> แพ้ กลับเมนู
        if (chancesLeft <= 0)
        {
            Show(gameOverPanel, true);
            yield return new WaitForSecondsRealtime(gameOverDuration);
            GoToMenu();
            yield break;
        }

        if (deathText != null)
            deathText.text = "YOU DIED\nChances left: " + chancesLeft;

        Show(deathPanel, true);
        yield return new WaitForSecondsRealtime(deathPanelDuration);
        Show(deathPanel, false);

        ResetStage(currentStage);

        Time.timeScale = 1f;
        dying = false;
    }

    // เริ่มด่านปัจจุบันใหม่ตั้งแต่ Wave 1
    void ResetStage(int index)
    {
        if (stageRoutine != null) StopCoroutine(stageRoutine);

        ClearEnemies();
        ClearProjectiles();
        enemiesAlive = 0;
        Show(stageClearPanel, false);

        if (player != null)
        {
            PlayerHealth hp = player.GetComponent<PlayerHealth>();
            if (hp != null) hp.ResetHealth();

            MovePlayerTo(stages[index].playerStartPoint);
        }

        stageRoutine = StartCoroutine(RunStage(index));
    }

    void MovePlayerTo(Transform point)
    {
        if (point == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false; // ต้องปิดก่อนย้ายตำแหน่ง ไม่งั้นถูกดึงกลับ

        player.position = point.position;
        player.rotation = point.rotation;

        if (cc != null) cc.enabled = true;
    }

    void ClearEnemies()
    {
        foreach (GhostAI g in FindObjectsByType<GhostAI>(FindObjectsSortMode.None))
            Destroy(g.gameObject);
    }

    void ClearProjectiles()
    {
        foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            Destroy(p.gameObject);
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuSceneName);
    }

    // ---------------- UI ----------------
    void UpdateChancesHUD()
    {
        if (chancesText != null) chancesText.text = "Chances: " + chancesLeft;
    }

    void SetStatus(string text)
    {
        if (statusText != null) statusText.text = text;
    }

    void Show(GameObject go, bool on)
    {
        if (go != null) go.SetActive(on);
    }
}