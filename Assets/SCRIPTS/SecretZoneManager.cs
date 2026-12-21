using UnityEngine;

public class SecretZoneManager : MonoBehaviour
{
    public static SecretZoneManager Instance { get; private set; }

    [Header("=== НАСТРОЙКИ ===")]
    [Tooltip("Сколько всего секретных зон в игре")]
    public int totalSecrets = 5;

    [Tooltip("Номер медали за все секреты")]
    public int allSecretsMedalNumber = 6;

    private const string KEY_PREFIX = "SecretZone_";

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        CheckAllSecrets();
    }

    // === СТАТИКА ===

    public static bool IsCollectedGlobal(int secretId)
    {
        return PlayerPrefs.GetInt(KEY_PREFIX + secretId, 0) == 1;
    }

    public static int GetCollectedCountGlobal(int totalSecrets)
    {
        int count = 0;
        for (int i = 1; i <= totalSecrets; i++)
            if (IsCollectedGlobal(i)) count++;
        return count;
    }

    public static void CollectSecretGlobal(int secretId, int totalSecrets, int allSecretsMedalNumber)
    {
        if (IsCollectedGlobal(secretId)) return;

        PlayerPrefs.SetInt(KEY_PREFIX + secretId, 1);
        PlayerPrefs.Save();

        if (GetCollectedCountGlobal(totalSecrets) >= totalSecrets)
            MedalManager.SetMedalStateGlobal(allSecretsMedalNumber, true);
    }

    // === ИНСТАНС ===

    public void CollectSecret(int secretId, int totalSecretsOverride = -1, int medalOverride = -1)
    {
        int total = totalSecretsOverride > 0 ? totalSecretsOverride : totalSecrets;
        int medal = medalOverride > 0 ? medalOverride : allSecretsMedalNumber;

        CollectSecretGlobal(secretId, total, medal);
    }

    public int GetCollectedCount()
    {
        return GetCollectedCountGlobal(totalSecrets);
    }

    public bool IsAllCollected()
    {
        return GetCollectedCount() >= totalSecrets;
    }

    public void CheckAllSecrets()
    {
        if (IsAllCollected())
            MedalManager.SetMedalStateGlobal(allSecretsMedalNumber, true);
    }

    public void ResetAllSecrets()
    {
        for (int i = 1; i <= totalSecrets; i++)
            PlayerPrefs.DeleteKey(KEY_PREFIX + i);

        PlayerPrefs.Save();
    }

    public void FillAllSecrets()
    {
        for (int i = 1; i <= totalSecrets; i++)
            PlayerPrefs.SetInt(KEY_PREFIX + i, 1);

        PlayerPrefs.Save();
        MedalManager.SetMedalStateGlobal(allSecretsMedalNumber, true);
    }
}