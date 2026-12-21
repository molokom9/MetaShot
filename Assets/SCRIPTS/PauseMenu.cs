using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class PauseMenu : MonoBehaviour
{
    [Header("=== ПАНЕЛИ ===")]
    public GameObject menuPanel;
    public GameObject settingsPanel;

    [Header("=== КНОПКИ ===")]
    public Button continueButton;
    public Button settingsButton;
    public Button exitButton;
    public Button settingsBackButton;

    [Header("=== ИГРОК ===")]
    public PlayerController playerController;

    [Header("=== ОБЪЕКТЫ ДЛЯ ОТКЛЮЧЕНИЯ ===")]
    public GameObject[] objectsToDisable;

    [Header("=== СЦЕНА ===")]
    public string mainMenuSceneName = "MainMenu";

    [Header("=== НАСТРОЙКИ ===")]
    public bool pauseGame = true;
    public KeyCode menuKey = KeyCode.Escape;

    [Header("=== ТРЯСКА ===")]
    public bool enableShake = true;
    public float shakeDuration = 0.3f;
    public float shakeStrength = 8f;
    public float shakeFrequency = 30f;

    [Header("=== UI-НАВИГАЦИЯ ГЕЙМПАДОМ ===")]
    [Tooltip("Как часто (сек) можно переключать пункты стиком/крестовиной")]
    public float uiNavigateRepeatDelay = 0.25f;

    [Header("=== МУЗЫКА (ЗАТУХАНИЕ НА ПАУЗЕ) ===")]
    [Tooltip("Объекты с компонентом MusicTrigger. Если пусто — найдёт все в сцене.")]
    public MusicTrigger[] musicTriggers;

    [Tooltip("Длительность затухания музыки при открытии паузы (сек, реальное время)")]
    public float pauseFadeDuration = 1.2f;

    private bool isMenuOpen = false;
    private bool isSettingsOpen = false;

    private RectTransform shakeTarget;
    private Vector2 shakeOrigin;
    private float shakeTimer = 0f;

    private List<GameObject> activeObjects = new List<GameObject>();

    // UI-навигация
    private List<Selectable> currentSelectables = new List<Selectable>();
    private int currentSelectableIndex = 0;
    private float uiNavTimer = 0f;

    // Читы
    private CheatApplier cheatApplier;

    // Музыка
    private Coroutine musicFadeCoroutine;
    private readonly List<AudioSource> pausedMusic = new List<AudioSource>();

    void Start()
    {
        if (continueButton != null) continueButton.onClick.AddListener(OnContinueButton);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsButton);
        if (exitButton != null) exitButton.onClick.AddListener(OnExitToMenuButton);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(OnSettingsBackButton);

        if (playerController == null)
            playerController = FindObjectOfType<PlayerController>();

        cheatApplier = FindObjectOfType<CheatApplier>();

        if (menuPanel != null) menuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        isMenuOpen = false;
        isSettingsOpen = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (pauseGame) Time.timeScale = 1f;

        // SFX не должны глушиться
        AudioListener.pause = false;
    }

    void Update()
    {
        // SFX всегда слышны
        AudioListener.pause = false;

        if (Input.GetKeyDown(menuKey)) HandleEscape();
        if (GamepadInput.PadAvailable && GamepadInput.Start_Pressed) HandleEscape();

        if (isMenuOpen && GamepadInput.PadAvailable)
            HandleGamepadUINavigation();

        UpdateShake();
    }

    void HandleGamepadUINavigation()
    {
        if (Time.unscaledDeltaTime <= 0f) return;

        Vector2 nav = GamepadInput.UINavigate;
        if (nav.magnitude > 0.5f)
        {
            uiNavTimer -= Time.unscaledDeltaTime;
            if (uiNavTimer <= 0f)
            {
                uiNavTimer = uiNavigateRepeatDelay;
                MoveSelection(nav.y > 0.5f ? -1 : (nav.y < -0.5f ? 1 : 0));
            }
        }
        else uiNavTimer = 0f;

        if (GamepadInput.DPadDown_Pressed) MoveSelection(1);
        if (GamepadInput.DPadUp_Pressed) MoveSelection(-1);

        if (GamepadInput.UISubmit && EventSystem.current != null)
        {
            GameObject sel = EventSystem.current.currentSelectedGameObject;
            if (sel != null)
            {
                Button btn = sel.GetComponent<Button>();
                if (btn != null && btn.interactable) btn.onClick.Invoke();
            }
        }

        if (GamepadInput.UICancel)
        {
            if (isSettingsOpen) CloseSettings();
            else if (isMenuOpen) CloseMenu();
        }
    }

    void MoveSelection(int dir)
    {
        if (dir == 0 || currentSelectables.Count == 0) return;
        if (EventSystem.current == null) return;

        currentSelectableIndex = (currentSelectableIndex + dir + currentSelectables.Count) % currentSelectables.Count;
        EventSystem.current.SetSelectedGameObject(currentSelectables[currentSelectableIndex].gameObject);
    }

    void RebuildSelectables(GameObject panel)
    {
        currentSelectables.Clear();
        currentSelectableIndex = 0;
        if (panel == null) return;

        Selectable[] all = panel.GetComponentsInChildren<Selectable>(true);
        foreach (var s in all)
            if (s != null && s.interactable && s.gameObject.activeInHierarchy)
                currentSelectables.Add(s);

        if (currentSelectables.Count > 0 && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(currentSelectables[0].gameObject);
    }

    void HandleEscape()
    {
        if (isSettingsOpen) { CloseSettings(); return; }
        if (isMenuOpen) { CloseMenu(); return; }
        OpenMenu();
    }

    // === МУЗЫКА ===

    List<MusicTrigger> GetTriggers()
    {
        List<MusicTrigger> result = new List<MusicTrigger>();

        if (musicTriggers != null && musicTriggers.Length > 0)
        {
            foreach (var mt in musicTriggers)
                if (mt != null && !result.Contains(mt))
                    result.Add(mt);
        }
        else
        {
            foreach (var mt in FindObjectsOfType<MusicTrigger>(true))
                if (mt != null) result.Add(mt);
        }

        return result;
    }

    List<AudioSource> GetMusicAudioSources()
    {
        List<AudioSource> result = new List<AudioSource>();

        foreach (var mt in GetTriggers())
        {
            AudioSource src = mt.GetComponent<AudioSource>();
            if (src != null && !result.Contains(src))
                result.Add(src);
        }

        return result;
    }

    void PauseMusicWithFade()
    {
        if (musicFadeCoroutine != null)
            StopCoroutine(musicFadeCoroutine);

        pausedMusic.Clear();
        musicFadeCoroutine = StartCoroutine(FadeOutAndPauseRoutine());
    }

    IEnumerator FadeOutAndPauseRoutine()
    {
        List<AudioSource> sources = GetMusicAudioSources();
        Dictionary<AudioSource, float> startVols = new Dictionary<AudioSource, float>();

        foreach (var src in sources)
        {
            if (src == null) continue;
            if (src.isPlaying || src.volume > 0.001f)
                startVols[src] = src.volume;
        }

        if (startVols.Count > 0)
        {
            float elapsed = 0f;
            while (elapsed < pauseFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / pauseFadeDuration);

                foreach (var kv in startVols)
                    if (kv.Key != null)
                        kv.Key.volume = Mathf.Lerp(kv.Value, 0f, t);

                yield return null;
            }

            foreach (var kv in startVols)
            {
                AudioSource src = kv.Key;
                if (src == null) continue;

                src.volume = 0f;

                if (src.isPlaying)
                {
                    src.Pause();
                    if (!pausedMusic.Contains(src))
                        pausedMusic.Add(src);
                }
            }
        }

        musicFadeCoroutine = null;
    }

    // Пересчитывает громкость по актуальному значению из настроек
    void ApplyCurrentMusicVolumeToTriggers()
    {
        float vol = PlayerPrefs.GetFloat("MusicVolume", 1f);

        foreach (var mt in GetTriggers())
        {
            if (mt == null) continue;
            mt.ApplyMusicVolume(vol);
        }
    }

    void ResumeMusic()
    {
        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = null;
        }

        // 1) Обновляем громкость из настроек (учитывает слайдер, изменённый во время паузы)
        ApplyCurrentMusicVolumeToTriggers();

        // 2) Снимаем паузу
        foreach (var src in pausedMusic)
            if (src != null) src.UnPause();
        pausedMusic.Clear();

        AudioListener.pause = false;
    }

    public void OpenMenu()
    {
        isMenuOpen = true;

        if (menuPanel != null) menuPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        isSettingsOpen = false;

        // Затухание музыки до паузы (пока объекты ещё активны)
        PauseMusicWithFade();

        if (pauseGame)
        {
            if (cheatApplier != null)
                cheatApplier.SetPaused(true);
            else
                Time.timeScale = 0f;
        }

        if (playerController != null)
        {
            Rigidbody rb = playerController.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetPlayerEnabled(false);
        DisableObjects();

        RebuildSelectables(menuPanel);

        if (enableShake && menuPanel != null)
            StartShake(menuPanel.GetComponent<RectTransform>());
    }

    public void CloseMenu()
    {
        isMenuOpen = false;

        if (menuPanel != null) menuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        isSettingsOpen = false;

        StopShake();

        if (pauseGame)
        {
            if (cheatApplier != null)
                cheatApplier.SetPaused(false);
            else
                Time.timeScale = 1f;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        SetPlayerEnabled(true);
        EnableObjects();

        ResumeMusic();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OpenSettings()
    {
        isSettingsOpen = true;

        if (menuPanel != null) menuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);

        RebuildSelectables(settingsPanel);

        if (enableShake && settingsPanel != null)
            StartShake(settingsPanel.GetComponent<RectTransform>());
    }

    public void CloseSettings()
    {
        isSettingsOpen = false;

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);

        RebuildSelectables(menuPanel);

        if (enableShake && menuPanel != null)
            StartShake(menuPanel.GetComponent<RectTransform>());
    }

    void SetPlayerEnabled(bool state)
    {
        if (playerController != null) playerController.enabled = state;
    }

    void DisableObjects()
    {
        activeObjects.Clear();
        if (objectsToDisable == null) return;

        for (int i = 0; i < objectsToDisable.Length; i++)
        {
            GameObject go = objectsToDisable[i];
            if (go == null) continue;
            if (go.activeSelf) { activeObjects.Add(go); go.SetActive(false); }
        }
    }

    void EnableObjects()
    {
        for (int i = 0; i < activeObjects.Count; i++)
            if (activeObjects[i] != null) activeObjects[i].SetActive(true);
        activeObjects.Clear();
    }

    void StartShake(RectTransform target)
    {
        if (target == null) return;
        shakeTarget = target;
        shakeOrigin = target.anchoredPosition;
        shakeTimer = shakeDuration;
    }

    void StopShake()
    {
        if (shakeTarget != null) shakeTarget.anchoredPosition = shakeOrigin;
        shakeTarget = null;
        shakeTimer = 0f;
    }

    void UpdateShake()
    {
        if (shakeTarget == null || shakeTimer <= 0f) return;
        shakeTimer -= Time.unscaledDeltaTime;
        if (shakeTimer <= 0f)
        {
            shakeTarget.anchoredPosition = shakeOrigin;
            shakeTarget = null;
            return;
        }
        float t = shakeTimer / shakeDuration;
        float strength = shakeStrength * t;
        float offsetX = Mathf.Sin(Time.unscaledTime * shakeFrequency) * strength;
        float offsetY = Mathf.Cos(Time.unscaledTime * shakeFrequency * 1.3f) * strength;
        shakeTarget.anchoredPosition = shakeOrigin + new Vector2(offsetX, offsetY);
    }

    void OnContinueButton() { CloseMenu(); }
    void OnSettingsButton() { OpenSettings(); }
    void OnSettingsBackButton() { CloseSettings(); }

    void OnExitToMenuButton()
    {
        if (cheatApplier != null)
            cheatApplier.SetPaused(false);
        else
            Time.timeScale = 1f;

        AudioListener.pause = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}