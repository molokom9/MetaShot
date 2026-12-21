using UnityEngine;

public class SecretZoneTrigger : MonoBehaviour
{
    [Header("=== ЗОНА-СЕКРЕТ ===")]
    [Tooltip("Уникальный ID зоны (1, 2, 3...)")]
    public int secretId = 1;

    [Tooltip("Сколько всего секретных зон в игре (нужно для медали)")]
    public int totalSecrets = 5;

    [Tooltip("Номер медали за все секреты")]
    public int allSecretsMedalNumber = 6;

    [Tooltip("Тег игрока")]
    public string playerTag = "Player";

    [Tooltip("Выключать зону после срабатывания (чтобы не срабатывала дважды)")]
    public bool disableAfterTrigger = false;

    private bool triggered = false;

    void Start()
    {
        // Если секрет уже найден — можно скрыть объект (по желанию)
        if (SecretZoneManager.IsCollectedGlobal(secretId) && disableAfterTrigger)
            gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        Transform t = other.transform;
        bool isPlayer = false;
        while (t != null)
        {
            if (t.CompareTag(playerTag)) { isPlayer = true; break; }
            t = t.parent;
        }
        if (!isPlayer) return;

        triggered = true;

        if (SecretZoneManager.Instance != null)
            SecretZoneManager.Instance.CollectSecret(secretId, totalSecrets, allSecretsMedalNumber);
        else
            SecretZoneManager.CollectSecretGlobal(secretId, totalSecrets, allSecretsMedalNumber);

        if (disableAfterTrigger)
            gameObject.SetActive(false);
    }
}