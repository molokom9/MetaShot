using UnityEngine;
using UnityEngine.SceneManagement;

public class CheatManager : MonoBehaviour
{
    public static CheatManager Instance;

    // ===== ФЛАГИ ЧИТОВ (добавляй сюда новые) =====
    public static bool SpeedMode = false;    // sspeed
    public static bool GodMode = false;      // godmode
    public static bool InfiniteAmmo = false; // semki
    public static bool Chifir = false;       // chifir
    public static bool PayneMode = false;    // payne

    // ===== НАСТРОЙКИ =====
    public float speedMultiplier = 1.5f;
    public AudioSource sfxSource;
    public AudioClip cheatSound;

    [Header("Где работает ввод")]
    public bool onlyInMenu = true;           // true = только в сцене меню
    public string menuSceneName = "Menu";    // имя сцены меню

    // ===== БУФЕР ВВОДА =====
    private string buffer = "";
    private const int MAX_BUFFER = 20;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            // PlayerPrefs НЕ используем — читы сбрасываются при перезапуске
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        // Если ввод только в меню — проверяем сцену
        if (onlyInMenu && SceneManager.GetActiveScene().name != menuSceneName)
            return;

        foreach (char c in Input.inputString)
        {
            if (char.IsLetterOrDigit(c))
            {
                buffer += char.ToLower(c);
                if (buffer.Length > MAX_BUFFER)
                    buffer = buffer.Substring(buffer.Length - MAX_BUFFER);

                CheckBuffer();
            }
        }
    }

    void CheckBuffer()
    {
        // === НОВЫЕ ЧИТЫ ДОБАВЛЯЙ СЮДА ===
        if (buffer.EndsWith("sspeed")) { SpeedMode = !SpeedMode; OnCheat("sspeed"); buffer = ""; return; }
        if (buffer.EndsWith("godmode")) { GodMode = !GodMode; OnCheat("godmode"); buffer = ""; return; }
        if (buffer.EndsWith("semki")) { InfiniteAmmo = !InfiniteAmmo; OnCheat("semki"); buffer = ""; return; }
        if (buffer.EndsWith("chifir")) { Chifir = !Chifir; OnCheat("chifir"); buffer = ""; return; }
        if (buffer.EndsWith("payne")) { PayneMode = !PayneMode; OnCheat("payne"); buffer = ""; return; }
    }

    void OnCheat(string code)
    {
        PlaySound();
        Debug.Log("Чит активирован: " + code);
    }

    void PlaySound()
    {
        if (sfxSource != null && cheatSound != null)
            sfxSource.PlayOneShot(cheatSound);
    }

    // Сброс всех читов (если понадобится)
    public void ResetAllCheats()
    {
        SpeedMode = false;
        GodMode = false;
        InfiniteAmmo = false;
        Chifir = false;
        PayneMode = false;
        Time.timeScale = 1f;
        buffer = "";
        Debug.Log("Все читы сброшены");
    }
}