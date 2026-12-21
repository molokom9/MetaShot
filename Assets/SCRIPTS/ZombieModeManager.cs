using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

[DefaultExecutionOrder(-1000)]
public class ZombieModeManager : MonoBehaviour
{
    [Header("=== ВКЛЮЧЕНИЕ РЕЖИМА ===")]
    public bool zombieModeEnabled = true;

    [Header("=== ВРЕМЯ ===")]
    public float realSecondsPerGameHour = 240f;
    public TMP_Text hoursText;
    public string hoursFormat = "Survived: {0:0.0} h.";
    public bool showDecimalHours = true;

    [Header("=== ДОСТИЖЕНИЯ ЗОМБИ-РЕЖИМА ===")]
    [Tooltip("Номер медали за 5 часов")]
    public int survive5HoursMedalNumber = 5;

    [Tooltip("Номер медали за 20 часов")]
    public int survive20HoursMedalNumber = 4;

    [Tooltip("Сколько часов для медали №4 (20 часов)")]
    public float targetHoursForMedal20 = 20f;

    [Header("=== СПАВН ЗОМБИ ===")]
    public GameObject zombiePrefab;
    public Transform[] spawnPoints;
    public int baseZombiesPerHour = 3;
    public int zombiesAddedPerHour = 5;
    public float spawnInterval = 2f;
    public int maxZombiesAlive = 100;
    public string zombieTag = "NPC";

    [Header("=== НАСТРОЙКИ СПАВНА (РАЗБРОС) ===")]
    public float spawnScatterRadius = 4f;
    public LayerMask groundLayer = ~0;
    public LayerMask obstacleLayer = ~0;

    [Header("=== СПАВН ЛУТА ===")]
    public GameObject[] ammoPrefabs;
    public GameObject[] weaponPrefabs;
    public float lootSpawnInterval = 8f;
    public float lootSpawnRadius = 12f;
    [Range(0f, 1f)] public float weaponSpawnChance = 0.3f;
    public float lootLifetime = 180f;

    [Header("=== ОТЛАДКА ===")]
    public bool enableDebugKey = true;
    public KeyCode debugSpawnKey = KeyCode.X;
    public int debugSpawnCount = 3;
    public KeyCode debugAddTimeKey = KeyCode.Z;
    public float debugAddTimeAmount = 1f;

    [Header("=== ИГРОК ===")]
    public PlayerHealth playerHealth;
    public GameObject playerObject;

    [Header("=== UI СМЕРТИ ===")]
    public TMP_Text survivedHoursText;
    public TMP_Text recordText;
    public string survivedFormat = "You survived: {0:0.0} h.";
    public string recordFormat = "Record: {0:0.0} h.";
    public string newRecordFormat = "NEW RECORD: {0:0.0} h!";

    [Header("=== КНОПКИ ===")]
    public Button resetRecordButton;

    [Header("=== МОГИЛА ===")]
    public TMP_Text graveText;
    public string graveFormat = "Best result:\n{0:0.0} h.";

    private const string BEST_RECORD_KEY = "ZombieMode_BestHours";
    private float gameHoursElapsed = 0f;
    private int lastTriggeredHour = -1;
    private bool zombieModeActive = false;

    private Coroutine waveCoroutine;
    private Coroutine lootCoroutine;
    private Coroutine deathUICoroutine;

    private bool deathHandled = false;
    private float bestRecord = 0f;
    private List<GameObject> spawnedZombies = new List<GameObject>();
    private float lastDisplayedHours = -1f;

    private bool medal5Given = false;
    private bool medal20Given = false;

    void Awake()
    {
        GameSave.SetZombieMode(zombieModeEnabled);
    }

    void Start()
    {
        if (!zombieModeEnabled)
        {
            zombieModeActive = false;
            enabled = false;
            return;
        }

        zombieModeActive = true;

        if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerObject == null && playerHealth != null) playerObject = playerHealth.gameObject;

        if (playerHealth != null)
        {
            if (recordText != null && playerHealth.quoteText != null && recordText == playerHealth.quoteText)
                Debug.LogError("[ZombieMode] ОШИБКА: recordText и quoteText указывают на ОДИН объект!");
            if (survivedHoursText != null && playerHealth.quoteText != null && survivedHoursText == playerHealth.quoteText)
                Debug.LogError("[ZombieMode] ОШИБКА: survivedHoursText и quoteText указывают на ОДИН объект!");
        }

        if (resetRecordButton != null) resetRecordButton.onClick.AddListener(ResetBestRecord);

        bestRecord = PlayerPrefs.GetFloat(BEST_RECORD_KEY, 0f);
        UpdateGraveText();
        UpdateHoursUI(true);

        TriggerHour(0);
        lastTriggeredHour = 0;
        lootCoroutine = StartCoroutine(SpawnLootRoutine());
    }

    void Update()
    {
        if (!zombieModeActive || deathHandled) return;

        if (playerHealth != null && playerHealth.IsDead())
        {
            HandleDeath();
            return;
        }

        if (realSecondsPerGameHour > 0f)
            gameHoursElapsed += Time.deltaTime / realSecondsPerGameHour;

        UpdateHoursUI();
        CheckSurvivalMedals();

        int currentHour = Mathf.FloorToInt(gameHoursElapsed);
        if (currentHour > lastTriggeredHour)
        {
            lastTriggeredHour = currentHour;
            TriggerHour(currentHour);
        }

        if (enableDebugKey)
        {
            if (Input.GetKeyDown(debugSpawnKey)) DebugSpawn();
            if (Input.GetKeyDown(debugAddTimeKey)) DebugAddTime();
        }
    }

    void CheckSurvivalMedals()
    {
        if (!medal5Given && gameHoursElapsed >= 5f)
        {
            medal5Given = true;
            MedalManager.SetMedalStateGlobal(survive5HoursMedalNumber, true);
        }

        if (!medal20Given && gameHoursElapsed >= targetHoursForMedal20)
        {
            medal20Given = true;
            MedalManager.SetMedalStateGlobal(survive20HoursMedalNumber, true);
        }
    }

    void DebugAddTime()
    {
        gameHoursElapsed += debugAddTimeAmount;
        Debug.Log($"[ZombieMode] ДОБАВЛЕНО ВРЕМЕНИ: +{debugAddTimeAmount} ч.");
        CheckSurvivalMedals();
    }

    void TriggerHour(int hour)
    {
        int total = baseZombiesPerHour + hour * zombiesAddedPerHour;
        if (total <= 0) return;

        Debug.Log($"[ZombieMode] Наступил {hour} час. Спавним зомби: {total}");

        if (waveCoroutine != null) StopCoroutine(waveCoroutine);
        waveCoroutine = StartCoroutine(SpawnWave(total));
    }

    IEnumerator SpawnWave(int total)
    {
        int spawned = 0;
        while (spawned < total)
        {
            if (maxZombiesAlive > 0 && CountAliveZombies() >= maxZombiesAlive)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }
            SpawnOneZombie();
            spawned++;
            yield return new WaitForSeconds(spawnInterval);
        }
        waveCoroutine = null;
    }

    void SpawnOneZombie()
    {
        if (zombiePrefab == null) return;

        Vector3 basePos = Vector3.zero;
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform sp = spawnPoints[Random.Range(0, spawnPoints.Length)];
            if (sp != null) basePos = sp.position;
        }
        else if (playerObject != null)
        {
            Vector3 fwd = playerObject.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            basePos = playerObject.transform.position + fwd.normalized * 10f;
        }

        Vector3 finalPos = GetSafeSpawnPosition(basePos);

        GameObject zombie = Instantiate(zombiePrefab, finalPos, zombiePrefab.transform.rotation);
        if (zombie.GetComponent<DoomBillboard>() == null) zombie.AddComponent<DoomBillboard>();
        spawnedZombies.Add(zombie);
    }

    Vector3 GetSafeSpawnPosition(Vector3 basePosition)
    {
        int maxAttempts = 15;
        float checkRadius = 0.5f;

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * spawnScatterRadius;
            Vector3 randomPoint = basePosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

            if (Physics.Raycast(randomPoint + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f, groundLayer))
            {
                Vector3 groundPos = hit.point + Vector3.up * 0.1f;

                if (!Physics.CheckSphere(groundPos + Vector3.up * 1f, checkRadius, obstacleLayer))
                {
                    return groundPos;
                }
            }
        }

        return basePosition;
    }

    void DebugSpawn()
    {
        for (int i = 0; i < debugSpawnCount; i++) SpawnOneZombie();
    }

    int CountAliveZombies()
    {
        spawnedZombies.RemoveAll(zombie => zombie == null);
        return spawnedZombies.Count;
    }

    IEnumerator SpawnLootRoutine()
    {
        while (!deathHandled)
        {
            yield return new WaitForSeconds(lootSpawnInterval);
            if (deathHandled) yield break;
            SpawnRandomLoot();
        }
    }

    void SpawnRandomLoot()
    {
        bool hasAmmo = ammoPrefabs != null && ammoPrefabs.Length > 0;
        bool hasWeapons = weaponPrefabs != null && weaponPrefabs.Length > 0;
        if (!hasAmmo && !hasWeapons) return;

        GameObject prefabToSpawn = null;

        if (hasWeapons && Random.value < weaponSpawnChance)
            prefabToSpawn = weaponPrefabs[Random.Range(0, weaponPrefabs.Length)];
        else if (hasAmmo)
            prefabToSpawn = ammoPrefabs[Random.Range(0, ammoPrefabs.Length)];
        else if (hasWeapons)
            prefabToSpawn = weaponPrefabs[Random.Range(0, weaponPrefabs.Length)];

        if (prefabToSpawn == null) return;

        Vector3 spawnPos = Vector3.zero;
        if (playerObject != null)
        {
            Vector2 randomCircle = Random.insideUnitCircle * lootSpawnRadius;
            Vector3 randomPoint = playerObject.transform.position + new Vector3(randomCircle.x, 0, randomCircle.y);
            if (Physics.Raycast(randomPoint + Vector3.up * 15f, Vector3.down, out RaycastHit hit, 30f))
                spawnPos = hit.point + Vector3.up * 0.5f;
            else
                spawnPos = playerObject.transform.position + new Vector3(randomCircle.x, 0, randomCircle.y);
        }
        else if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform sp = spawnPoints[Random.Range(0, spawnPoints.Length)];
            spawnPos = sp.position;
        }

        GameObject lootObj = Instantiate(prefabToSpawn, spawnPos, prefabToSpawn.transform.rotation);
        if (lootObj.GetComponent<DoomBillboard>() == null) lootObj.AddComponent<DoomBillboard>();
        if (lootLifetime > 0f) Destroy(lootObj, lootLifetime);
    }

    void UpdateHoursUI(bool forceUpdate = false)
    {
        if (hoursText == null) return;
        float currentDisplayVal = showDecimalHours ? Mathf.Round(gameHoursElapsed * 10f) / 10f : Mathf.FloorToInt(gameHoursElapsed);
        if (forceUpdate || currentDisplayVal != lastDisplayedHours)
        {
            lastDisplayedHours = currentDisplayVal;
            hoursText.text = string.Format(hoursFormat, currentDisplayVal);
        }
    }

    void UpdateGraveText()
    {
        if (graveText != null) graveText.text = string.Format(graveFormat, bestRecord);
    }

    void HandleDeath()
    {
        if (deathHandled) return;
        deathHandled = true;

        if (waveCoroutine != null) { StopCoroutine(waveCoroutine); waveCoroutine = null; }
        if (lootCoroutine != null) { StopCoroutine(lootCoroutine); lootCoroutine = null; }

        float finalHours = gameHoursElapsed;
        bool newRecord = finalHours > bestRecord + 0.01f;

        if (newRecord)
        {
            bestRecord = finalHours;
            PlayerPrefs.SetFloat(BEST_RECORD_KEY, bestRecord);
            PlayerPrefs.Save();
        }

        UpdateGraveText();

        if (deathUICoroutine != null) StopCoroutine(deathUICoroutine);
        deathUICoroutine = StartCoroutine(UpdateDeathUIAfterDelay(finalHours, newRecord));
    }

    IEnumerator UpdateDeathUIAfterDelay(float finalHours, bool newRecord)
    {
        if (playerHealth != null && playerHealth.gameOverPanel != null)
        {
            while (!playerHealth.gameOverPanel.activeInHierarchy)
                yield return null;
        }
        else yield return new WaitForSecondsRealtime(2f);

        yield return null;

        string finalRecordString = newRecord ? string.Format(newRecordFormat, bestRecord) : string.Format(recordFormat, bestRecord);

        if (survivedHoursText != null)
        {
            survivedHoursText.gameObject.SetActive(true);
            survivedHoursText.text = string.Format(survivedFormat, finalHours);
        }

        if (recordText != null)
        {
            recordText.gameObject.SetActive(true);
            recordText.text = finalRecordString;
        }

        deathUICoroutine = null;
    }

    public void ResetBestRecord()
    {
        PlayerPrefs.DeleteKey(BEST_RECORD_KEY);
        PlayerPrefs.Save();
        bestRecord = 0f;
        UpdateGraveText();
        if (recordText != null) recordText.text = string.Format(recordFormat, bestRecord);
    }
}

public class DoomBillboard : MonoBehaviour
{
    private Transform camTransform;
    void Start() { if (Camera.main != null) camTransform = Camera.main.transform; }
    void LateUpdate()
    {
        if (camTransform == null) { if (Camera.main != null) camTransform = Camera.main.transform; else return; }
        Vector3 lookPos = camTransform.position;
        lookPos.y = transform.position.y;
        transform.LookAt(lookPos);
        transform.rotation = transform.rotation * Quaternion.Euler(90, 0, 0);
    }
}