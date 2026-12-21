using UnityEngine;

public class AchievementTrigger : MonoBehaviour
{
    [Header("=== ДОСТИЖЕНИЕ ===")]
    [Tooltip("Номер медали (1 = прохождение игры)")]
    public int medalNumber = 1;

    [Tooltip("Только один раз за сцену")]
    public bool triggerOnce = true;

    [Tooltip("Тег игрока")]
    public string playerTag = "Player";

    [Tooltip("Выключить объект триггера после срабатывания")]
    public bool disableAfterTrigger = false;

    private bool triggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (triggered && triggerOnce) return;

        Transform t = other.transform;
        bool isPlayer = false;
        while (t != null)
        {
            if (t.CompareTag(playerTag)) { isPlayer = true; break; }
            t = t.parent;
        }
        if (!isPlayer) return;

        triggered = true;
        MedalManager.SetMedalStateGlobal(medalNumber, true);

        if (disableAfterTrigger)
            gameObject.SetActive(false);
    }
}