using UnityEngine;
using System.Collections;

public class CheatApplier : MonoBehaviour
{
    [Header("Ссылки")]
    public PlayerController player;          // перетащи сюда PlayerController

    [Header("Настройки")]
    public float speedMultiplier = 1.5f;

    [Header("Payne (bullet time)")]
    public float payneSlowScale = 0.2f;       // до какого timeScale замедляем
    public float payneSlowInDuration = 0.15f; // за сколько плавно замедляемся
    public float payneHoldDuration = 0.25f;   // сколько держим замедление
    public float payneReturnDuration = 0.5f;  // за сколько плавно возвращаемся

    // ===== ПАУЗА =====
    private bool isPaused = false;
    private float pausedTimeScale = 1f;

    // ===== PAYNE =====
    private Coroutine payneRoutine;

    // ===== БАЗОВЫЕ СКОРОСТИ ИГРОКА =====
    private bool baseSaved = false;
    private float baseWalk, baseRun, baseAccel;

    void Start()
    {
        ApplyAll();
        ApplyAudioPitch();
    }

    void Update()
    {
        ApplyContinuous();
    }

    void ApplyAll()
    {
        ApplySpeed();
        ApplyPlayerSpeed();
        ApplyAudioPitch();
    }

    void ApplyContinuous()
    {
        if (isPaused) return;
        if (payneRoutine != null) return;

        ApplySpeed();
        ApplyPlayerSpeed();
    }

    void ApplySpeed()
    {
        float target = CheatManager.SpeedMode ? speedMultiplier : 1f;

        if (!Mathf.Approximately(Time.timeScale, target))
            Time.timeScale = target;
    }

    void ApplyPlayerSpeed()
    {
        if (player == null) return;

        float mult = CheatManager.SpeedMode ? speedMultiplier : 1f;

        if (!baseSaved)
        {
            baseWalk = player.walkSpeed;
            baseRun = player.runSpeed;
            baseAccel = player.acceleration;
            baseSaved = true;
        }

        player.walkSpeed = baseWalk * mult;
        player.runSpeed = baseRun * mult;
        player.acceleration = baseAccel * mult;
    }

    void ApplyAudioPitch()
    {
        float mult = CheatManager.SpeedMode ? speedMultiplier : 1f;

        foreach (var src in FindObjectsOfType<AudioSource>())
        {
            if (src == null) continue;
            if (CheatManager.Instance != null && src == CheatManager.Instance.sfxSource) continue;

            src.pitch = mult;
        }
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;

        if (paused)
        {
            if (payneRoutine != null)
            {
                StopCoroutine(payneRoutine);
                payneRoutine = null;
            }

            pausedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        else
        {
            Time.timeScale = CheatManager.SpeedMode ? speedMultiplier : 1f;
            AudioListener.pause = false;
            ApplyAudioPitch();
        }
    }

    // ===== PAYNE (bullet time) — плавный =====
    public void TriggerPayne()
    {
        if (!CheatManager.PayneMode) return;
        if (isPaused) return;

        if (payneRoutine != null) StopCoroutine(payneRoutine);
        payneRoutine = StartCoroutine(PayneRoutine());
    }

    IEnumerator PayneRoutine()
    {
        float target = CheatManager.SpeedMode ? speedMultiplier : 1f;
        float startScale = Time.timeScale;

        // 1. Плавно замедляемся от текущего timeScale до payneSlowScale
        float elapsed = 0f;
        while (elapsed < payneSlowInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / payneSlowInDuration);
            // SmoothStep для мягкого входа
            t = Mathf.SmoothStep(0f, 1f, t);
            Time.timeScale = Mathf.Lerp(startScale, payneSlowScale, t);
            yield return null;
        }
        Time.timeScale = payneSlowScale;

        // 2. Держим замедление
        yield return new WaitForSecondsRealtime(payneHoldDuration);

        // 3. Плавно возвращаемся к целевому значению
        elapsed = 0f;
        while (elapsed < payneReturnDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / payneReturnDuration);
            t = Mathf.SmoothStep(0f, 1f, t);
            Time.timeScale = Mathf.Lerp(payneSlowScale, target, t);
            yield return null;
        }

        Time.timeScale = target;
        payneRoutine = null;
    }
}