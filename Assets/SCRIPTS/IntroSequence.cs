using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IntroSequence : MonoBehaviour
{
    [Header("Панели (CanvasGroup)")]
    [SerializeField] private CanvasGroup blackPanel;
    [SerializeField] private CanvasGroup warningPanel;
    [SerializeField] private CanvasGroup splashPanel;

    [Header("Анимация заставки")]
    [SerializeField] private RectTransform imageFromRight;
    [SerializeField] private RectTransform imageFromLeft;
    [SerializeField] private TMP_Text blinkText;
    [SerializeField] private float slideDuration = 0.35f;
    [SerializeField] private float slideOffset = 800f;
    [SerializeField] private float blinkInterval = 0.5f;

    [Header("8-битное покачивание персонажей")]
    [Tooltip("Амплитуда покачивания по Y (в UI-единицах).")]
    [SerializeField] private float bobAmplitude = 24f;
    [Tooltip("Интервал между переключениями позиции (0.15–0.3 — типичный 8-бит).")]
    [Min(0.01f)]
    [SerializeField] private float bobInterval = 0.22f;

    [Header("Аудио")]
    [Tooltip("Фоновая музыка. Играет с заставки и не останавливается после интро.")]
    [SerializeField] private AudioSource splashMusic;
    [Tooltip("Звук при нажатии любой кнопки на заставке.")]
    [SerializeField] private AudioSource pressSound;
    [Range(0f, 1f)]
    [SerializeField] private float pressSoundVolume = 0.8f;

    [Header("Настройки интро")]
    [SerializeField] private float initialBlackHold = 1f;
    [SerializeField] private float fadeInSpeed = 0.6f;
    [SerializeField] private float warningHold = 4f;
    [SerializeField] private float fadeToSplash = 0.6f;
    [SerializeField] private float warningFadeOut = 0.6f;
    [SerializeField] private float splashInputDelay = 1f;
    [SerializeField] private float fastFadeOut = 0.3f;

    [Header("Idle-заставка «Нажмите для продолжения»")]
    [Tooltip("Секунды бездействия в меню до показа заставки. 0 = выключено.")]
    [Min(0f)]
    [SerializeField] private float idleTimeout = 60f;
    [SerializeField] private float idleFadeInDuration = 0.6f;
    [SerializeField] private float idleFadeOutDuration = 0.3f;
    [Tooltip("Пауза после появления, перед тем как принимать нажатие (анти-дребезг).")]
    [Min(0f)]
    [SerializeField] private float idleInputCooldown = 0.15f;
    [Tooltip("Выезжать ли персонажам при повторном показе (как в интро).")]
    [SerializeField] private bool idleSplashSlideIn = false;

    [Header("Блокировка Idle-заставки")]
    [Tooltip("Если этот объект активен (например, меню паузы или настройки), Idle-заставка НЕ будет появляться.")]
    [SerializeField] private GameObject blockIdleIfActive;

    private bool anyKeyPressed;
    private bool inputEnabled;
    private bool skipWarningPressed;
    private Coroutine blinkRoutine;
    private Coroutine charLeftRoutine;
    private Coroutine charRightRoutine;
    private Coroutine idleWatchRoutine;

    private Vector2 leftBasePos;
    private Vector2 rightBasePos;

    private Vector3 lastMousePos;
    private bool hasLastMousePos;

    private void Awake()
    {
        if (blackPanel) blackPanel.gameObject.SetActive(false);
        if (warningPanel) warningPanel.gameObject.SetActive(false);
        if (splashPanel) splashPanel.gameObject.SetActive(false);

        if (imageFromLeft) leftBasePos = imageFromLeft.anchoredPosition;
        if (imageFromRight) rightBasePos = imageFromRight.anchoredPosition;

        if (splashMusic)
        {
            splashMusic.playOnAwake = false;
            splashMusic.loop = true;
            splashMusic.Stop();
        }

        if (pressSound)
        {
            pressSound.playOnAwake = false;
            pressSound.loop = false;
        }

        inputEnabled = false;
    }

    private void Start() => StartCoroutine(PlayIntro());

    private void Update()
    {
        if (!skipWarningPressed && warningPanel != null
            && warningPanel.gameObject.activeInHierarchy
            && warningPanel.alpha > 0.05f)
        {
            if (Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                skipWarningPressed = true;
            }
        }

        if (inputEnabled && Input.anyKeyDown) anyKeyPressed = true;
    }

    // ============================================================
    // INTRO
    // ============================================================
    private IEnumerator PlayIntro()
    {
        // 1. Чёрный экран
        if (blackPanel)
        {
            blackPanel.gameObject.SetActive(true);
            blackPanel.alpha = 1f;
        }
        yield return new WaitForSecondsRealtime(initialBlackHold);

        // 2. Дисклеймер
        if (warningPanel)
        {
            warningPanel.gameObject.SetActive(true);
            warningPanel.alpha = 0f;
        }
        yield return Fade(warningPanel, 0f, 1f, fadeInSpeed);

        // 3. Держим дисклеймер — с возможностью пропуска
        float t = 0f;
        skipWarningPressed = false;
        while (t < warningHold && !skipWarningPressed)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        skipWarningPressed = false;

        // 4. Заставка + музыка
        if (splashPanel)
        {
            splashPanel.gameObject.SetActive(true);
            splashPanel.alpha = 1f;
            splashPanel.blocksRaycasts = true;
            splashPanel.interactable = true;
        }

        if (splashMusic && splashMusic.clip != null && !splashMusic.isPlaying)
            splashMusic.Play();

        // Персонажи выезжают и покачиваются
        StartCharacters(slideIn: true);

        if (blinkText)
        {
            blinkText.gameObject.SetActive(true);
            blinkRoutine = StartCoroutine(BlinkRoutine());
        }

        StartCoroutine(Fade(warningPanel, 1f, 0f, warningFadeOut));
        yield return Fade(blackPanel, 1f, 0f, fadeToSplash);

        yield return new WaitForSecondsRealtime(warningFadeOut);

        if (blackPanel) { blackPanel.alpha = 0f; blackPanel.gameObject.SetActive(false); }
        if (warningPanel) { warningPanel.alpha = 0f; warningPanel.gameObject.SetActive(false); }

        // 5. Пауза без ввода
        anyKeyPressed = false;
        yield return new WaitForSecondsRealtime(splashInputDelay);

        // 6. Включаем ввод
        anyKeyPressed = false;
        inputEnabled = true;

        // 7. Ждём нажатия
        yield return new WaitUntil(() => anyKeyPressed);
        inputEnabled = false;

        // 7.1 Звук нажатия
        if (pressSound && pressSound.clip != null)
            pressSound.PlayOneShot(pressSound.clip, pressSoundVolume);

        // 8. Финальное затухание
        StopCharacters();
        if (blinkRoutine != null) { StopCoroutine(blinkRoutine); blinkRoutine = null; }
        yield return Fade(splashPanel, 1f, 0f, fastFadeOut);

        // 9. Выключаем панели. Музыку НЕ трогаем — она уходит в меню.
        if (splashPanel)
        {
            splashPanel.gameObject.SetActive(false);
            splashPanel.blocksRaycasts = false;
            splashPanel.interactable = false;
        }
        if (blackPanel) blackPanel.gameObject.SetActive(false);
        if (warningPanel) warningPanel.gameObject.SetActive(false);

        // 10. Старт слежения за бездействием в меню
        if (idleTimeout > 0f)
            idleWatchRoutine = StartCoroutine(IdleWatchRoutine());
    }

    // ============================================================
    // IDLE (бездействие в меню)
    // ============================================================
    private IEnumerator IdleWatchRoutine()
    {
        float idleTime = 0f;
        while (true)
        {
            // ✅ НОВАЯ ПРОВЕРКА: Если объект-блокировщик активен, сбрасываем таймер и не показываем заставку
            if (blockIdleIfActive != null && blockIdleIfActive.activeInHierarchy)
            {
                idleTime = 0f;
                yield return null;
                continue; // Пропускаем остальную логику кадра
            }

            if (AnyUserInput())
                idleTime = 0f;
            else
                idleTime += Time.unscaledDeltaTime;

            if (idleTime >= idleTimeout)
            {
                idleTime = 0f;
                yield return ShowIdleSplash();
            }

            yield return null;
        }
    }

    private IEnumerator ShowIdleSplash()
    {
        if (splashPanel == null) yield break;

        // Показываем панель (плавно)
        splashPanel.gameObject.SetActive(true);
        splashPanel.alpha = 0f;
        splashPanel.blocksRaycasts = true;
        splashPanel.interactable = true;

        if (blinkText)
        {
            blinkText.gameObject.SetActive(true);
            blinkRoutine = StartCoroutine(BlinkRoutine());
        }

        // Покачивание (опционально — с выездом)
        StartCharacters(slideIn: idleSplashSlideIn);

        // Плавное появление
        yield return Fade(splashPanel, 0f, 1f, idleFadeInDuration);

        // Анти-дребезг: чтобы нажатие не сработало мгновенно
        float cd = idleInputCooldown;
        while (cd > 0f)
        {
            cd -= Time.unscaledDeltaTime;
            yield return null;
        }

        // Ждём любое нажатие
        yield return new WaitUntil(AnyUserInput);

        if (pressSound && pressSound.clip != null)
            pressSound.PlayOneShot(pressSound.clip, pressSoundVolume);

        // Останавливаем анимации
        StopCharacters();
        if (blinkRoutine != null) { StopCoroutine(blinkRoutine); blinkRoutine = null; }

        // Плавное исчезновение
        yield return Fade(splashPanel, 1f, 0f, idleFadeOutDuration);

        splashPanel.blocksRaycasts = false;
        splashPanel.interactable = false;
        splashPanel.gameObject.SetActive(false);

        // Возвращаем персонажей на базовые позиции
        if (imageFromLeft) imageFromLeft.anchoredPosition = leftBasePos;
        if (imageFromRight) imageFromRight.anchoredPosition = rightBasePos;
    }

    /// <summary>Есть ли любой ввод: клавиша, кнопка мыши, движение мыши, скролл, тач.</summary>
    private bool AnyUserInput()
    {
        if (Input.anyKeyDown) return true;
        if (Input.touchCount > 0) return true;
        if (Input.mouseScrollDelta.sqrMagnitude > 0.0001f) return true;

        Vector3 mp = Input.mousePosition;
        bool moved = false;
        if (hasLastMousePos)
        {
            // Любое движение мыши (чуть больше 0.3 пикселя), но игнорируем микродрожание
            if ((mp - lastMousePos).sqrMagnitude > 0.1f) moved = true;
        }
        lastMousePos = mp;
        hasLastMousePos = true;
        return moved;
    }

    // ============================================================
    // Персонажи: выезд + 8-битное покачивание
    // ============================================================
    private void StartCharacters(bool slideIn)
    {
        StopCharacters();

        // Разные начальные фазы -> анти-фаза (противостояние):
        // когда один вверху — второй внизу.
        if (imageFromRight)
            charRightRoutine = StartCoroutine(CharacterRoutine(imageFromRight, rightBasePos, +1f, 0f, slideIn));
        if (imageFromLeft)
            charLeftRoutine = StartCoroutine(CharacterRoutine(imageFromLeft, leftBasePos, -1f, bobInterval, slideIn));
    }

    private void StopCharacters()
    {
        if (charLeftRoutine != null) { StopCoroutine(charLeftRoutine); charLeftRoutine = null; }
        if (charRightRoutine != null) { StopCoroutine(charRightRoutine); charRightRoutine = null; }
    }

    private IEnumerator CharacterRoutine(RectTransform rt, Vector2 basePos, float slideDir,
                                         float bobPhaseOffset, bool slideIn)
    {
        if (rt == null) yield break;

        float slideTime = 0f;
        bool sliding = slideIn;
        float bobPhase = bobPhaseOffset;
        float halfPeriod = Mathf.Max(0.01f, bobInterval);

        // Если без выезда — сразу ставим в нужную фазу покачивания
        if (!slideIn)
        {
            float startStep = ((Mathf.FloorToInt(bobPhase / halfPeriod) % 2) == 0) ? 1f : -1f;
            rt.anchoredPosition = basePos + new Vector2(0f, startStep * bobAmplitude);
        }

        while (true)
        {
            // 1) Горизонтальный выезд
            float hOffset = 0f;
            if (sliding)
            {
                slideTime += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(slideTime / slideDuration);
                k = 1f - (1f - k) * (1f - k); // ease-out
                hOffset = Mathf.LerpUnclamped(slideOffset * slideDir, 0f, k);
                if (k >= 1f) sliding = false;
            }

            // 2) 8-битное ступенчатое покачивание (квадратная волна)
            bobPhase += Time.unscaledDeltaTime;
            float step = ((Mathf.FloorToInt(bobPhase / halfPeriod) % 2) == 0) ? 1f : -1f;
            float vOffset = step * bobAmplitude;

            rt.anchoredPosition = basePos + new Vector2(hOffset, vOffset);

            yield return null;
        }
    }

    // ============================================================
    // Прочие корутины
    // ============================================================
    private IEnumerator BlinkRoutine()
    {
        var c = blinkText.color;
        c.a = 1f;
        blinkText.color = c;

        while (true)
        {
            yield return new WaitForSecondsRealtime(blinkInterval);
            c.a = (c.a > 0.5f) ? 0f : 1f;
            blinkText.color = c;
        }
    }

    private IEnumerator Fade(CanvasGroup cg, float from, float to, float duration)
    {
        if (cg == null || !cg.gameObject.activeInHierarchy) yield break;
        cg.alpha = from;
        if (duration <= 0f) { cg.alpha = to; yield break; }

        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, time / duration);
            yield return null;
        }
        cg.alpha = to;
    }
}