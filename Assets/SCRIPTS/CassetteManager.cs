using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class CassetteManager : MonoBehaviour
{
    public static CassetteManager Instance { get; private set; }

    [Header("=== НАСТРОЙКИ ===")]
    public int totalCassettes = 10;

    [Header("=== UI ===")]
    public TMP_Text counterText;

    [Header("=== ОБЪЕКТЫ ПРИ СБОРЕ ВСЕХ ===")]
    public GameObject objectToHideOnComplete;
    public GameObject mauserToShowOnComplete;

    [Header("=== ДОСТИЖЕНИЕ ===")]
    [Tooltip("Номер медали за все кассеты")]
    public int allCassettesMedalNumber = 2;

    [Header("=== ОТЛАДКА ===")]
    public bool warnAboutDuplicates = true;

    private const string KEY_PREFIX = "SecretCassette_";
    private const string MAUSER_KEY = "SecretMauserUnlocked";

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        ValidateCassettes();
        RefreshUI();
        if (IsAllCollected())
        {
            ApplyUnlockState();
            MedalManager.SetMedalStateGlobal(allCassettesMedalNumber, true);
        }
    }

    void ValidateCassettes()
    {
        var pickups = FindObjectsOfType<CassettePickup>(true);
        var seen = new Dictionary<int, CassettePickup>();
        bool hasErrors = false;

        foreach (var p in pickups)
        {
            if (p == null) continue;

            if (p.cassetteNumber <= 0)
            {
                Debug.LogError($"[CassetteManager] Кассета '{p.name}' имеет номер {p.cassetteNumber}. Нужно 1..{totalCassettes}.", p);
                hasErrors = true;
                continue;
            }

            if (seen.TryGetValue(p.cassetteNumber, out var other))
            {
                Debug.LogError($"[CassetteManager] ДУБЛИКАТ номера {p.cassetteNumber}: '{other.name}' и '{p.name}'.", p);
                hasErrors = true;
            }
            else
            {
                seen[p.cassetteNumber] = p;
            }
        }

        if (pickups.Length != totalCassettes && warnAboutDuplicates)
        {
            Debug.LogWarning($"[CassetteManager] В сцене {pickups.Length} кассет, а totalCassettes = {totalCassettes}.", this);
        }

        if (hasErrors)
            Debug.LogError("[CassetteManager] Найдены ошибки в номерах кассет.", this);
    }

    [ContextMenu("Auto-Assign Numbers (1..N)")]
    public void AutoAssignNumbers()
    {
        var pickups = FindObjectsOfType<CassettePickup>(true);
        System.Array.Sort(pickups, (a, b) => string.CompareOrdinal(a.name, b.name));

        for (int i = 0; i < pickups.Length; i++)
        {
            pickups[i].cassetteNumber = i + 1;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(pickups[i]);
#endif
        }

        Debug.Log($"[CassetteManager] Назначены номера 1..{pickups.Length}.");
    }

    public bool IsCollected(int cassetteNumber)
    {
        return PlayerPrefs.GetInt(KEY_PREFIX + cassetteNumber, 0) == 1;
    }

    public int GetCollectedCount()
    {
        int count = 0;
        for (int i = 1; i <= totalCassettes; i++)
            if (IsCollected(i)) count++;
        return count;
    }

    public bool IsAllCollected()
    {
        return GetCollectedCount() >= totalCassettes;
    }

    public void Collect(int cassetteNumber)
    {
        if (IsCollected(cassetteNumber)) return;

        PlayerPrefs.SetInt(KEY_PREFIX + cassetteNumber, 1);
        PlayerPrefs.Save();

        RefreshUI();

        if (IsAllCollected())
        {
            ApplyUnlockState();
            MedalManager.SetMedalStateGlobal(allCassettesMedalNumber, true);
        }
    }

    void ApplyUnlockState()
    {
        PlayerPrefs.SetInt(MAUSER_KEY, 1);
        PlayerPrefs.Save();

        if (objectToHideOnComplete != null)
            objectToHideOnComplete.SetActive(false);

        if (mauserToShowOnComplete != null)
            mauserToShowOnComplete.SetActive(true);
    }

    public void RefreshUI()
    {
        if (counterText != null)
            counterText.text = $"{GetCollectedCount()}/{totalCassettes}";
    }

    public void FillAll()
    {
        for (int i = 1; i <= totalCassettes; i++)
            PlayerPrefs.SetInt(KEY_PREFIX + i, 1);

        PlayerPrefs.Save();
        RefreshUI();
        ApplyUnlockState();
        MedalManager.SetMedalStateGlobal(allCassettesMedalNumber, true);

        var pickups = FindObjectsOfType<CassettePickup>(true);
        foreach (var p in pickups)
            if (p != null) p.gameObject.SetActive(false);
    }

    public void ResetAll()
    {
        for (int i = 1; i <= totalCassettes; i++)
            PlayerPrefs.DeleteKey(KEY_PREFIX + i);

        PlayerPrefs.DeleteKey(MAUSER_KEY);
        PlayerPrefs.Save();

        RefreshUI();

        if (objectToHideOnComplete != null) objectToHideOnComplete.SetActive(true);
        if (mauserToShowOnComplete != null) mauserToShowOnComplete.SetActive(false);

        var pickups = FindObjectsOfType<CassettePickup>(true);
        foreach (var p in pickups)
            if (p != null) p.gameObject.SetActive(true);
    }
}