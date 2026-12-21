using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MedalManager : MonoBehaviour
{
    public static MedalManager Instance { get; private set; }

    [System.Serializable]
    public class MedalEntry
    {
        [Tooltip("Номер медали (для команды /medal 1 on)")]
        public int number = 1;

        [Tooltip("Название (необязательно)")]
        public string medalName = "Медаль";

        [Tooltip("Картинка медали в UI")]
        public Image iconImage;

        [Tooltip("Текст названия (необязательно)")]
        public TMP_Text nameText;

        [Tooltip("Скрывать название как '???' пока не получена")]
        public bool hideNameWhenLocked = false;

        [Header("Цвета (если спрайты не меняются)")]
        public Color lockedColor = Color.black;
        public Color unlockedColor = Color.white;

        [Header("Спрайты (необязательно)")]
        public Sprite lockedSprite;
        public Sprite unlockedSprite;
    }

    [Header("=== СПИСОК МЕДАЛЕЙ ===")]
    public List<MedalEntry> medals = new List<MedalEntry>();

    public const string KEY_PREFIX = "AchievementMedal_";

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        RefreshAll();
    }

    void OnEnable()
    {
        RefreshAll();
    }

    // === СТАТИКА (работает из любой сцены) ===

    public static bool IsUnlockedGlobal(int number)
    {
        return PlayerPrefs.GetInt(KEY_PREFIX + number, 0) == 1;
    }

    public static void SetMedalStateGlobal(int number, bool unlocked)
    {
        PlayerPrefs.SetInt(KEY_PREFIX + number, unlocked ? 1 : 0);
        PlayerPrefs.Save();

        if (Instance != null)
            Instance.SetMedalState(number, unlocked, false);
    }

    public static void UnlockGlobal(int number)
    {
        SetMedalStateGlobal(number, true);
    }

    // === ИНСТАНС ===

    public bool IsUnlocked(int number)
    {
        return IsUnlockedGlobal(number);
    }

    public void SetMedalState(int number, bool unlocked, bool save = true)
    {
        if (save)
        {
            PlayerPrefs.SetInt(KEY_PREFIX + number, unlocked ? 1 : 0);
            PlayerPrefs.Save();
        }

        MedalEntry entry = FindEntry(number);
        if (entry != null)
            UpdateEntryVisual(entry, unlocked);
        else
            Debug.LogWarning($"[MedalManager] Медаль с номером {number} не найдена в списке!");
    }

    public void Unlock(int number) => SetMedalState(number, true);
    public void Lock(int number) => SetMedalState(number, false);

    public void RefreshAll()
    {
        foreach (var entry in medals)
        {
            if (entry == null) continue;
            bool unlocked = IsUnlockedGlobal(entry.number);
            UpdateEntryVisual(entry, unlocked);
        }
    }

    public void ResetAllMedals()
    {
        foreach (var entry in medals)
        {
            if (entry == null) continue;
            PlayerPrefs.DeleteKey(KEY_PREFIX + entry.number);
        }
        PlayerPrefs.Save();
        RefreshAll();
    }

    private MedalEntry FindEntry(int number)
    {
        foreach (var e in medals)
            if (e != null && e.number == number) return e;
        return null;
    }

    private void UpdateEntryVisual(MedalEntry entry, bool unlocked)
    {
        if (entry.iconImage != null)
        {
            if (unlocked)
            {
                if (entry.unlockedSprite != null)
                    entry.iconImage.sprite = entry.unlockedSprite;
                entry.iconImage.color = entry.unlockedColor;
            }
            else
            {
                if (entry.lockedSprite != null)
                    entry.iconImage.sprite = entry.lockedSprite;
                entry.iconImage.color = entry.lockedColor;
            }
        }

        if (entry.nameText != null && !string.IsNullOrEmpty(entry.medalName))
        {
            if (entry.hideNameWhenLocked)
                entry.nameText.text = unlocked ? entry.medalName : "???";
            else
                entry.nameText.text = entry.medalName;
        }
    }
}