using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject settingsPanel;
    public GameObject confirmPanel;

    [Header("Scenes")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Buttons")]
    public Button resumeButton; // у неё свой звук, обычный клик на неё не вешаем

    [Header("Sounds")]
    public AudioClip clickSound;
    public float clickStartOffset = 0.08f; // сколько секунд тишины в начале клика пропустить
    public AudioClip hoverSound;
    [Range(0f, 1f)] public float hoverVolume = 0.4f;
    public AudioClip pauseOpenSound;
    public AudioClip pauseCloseSound;

    [Header("Button skin")]
    public Sprite buttonFillSprite;
    public Sprite buttonFrameSprite;

    private bool isPaused = false;
    private AudioSource clickSource;
    private AudioSource hoverSource;
    private AudioSource panelSource;

    void Awake()
    {
        // На случай, если Time.timeScale залип на 0 после прошлого теста
        Time.timeScale = 1f;
        isPaused = false;

        // Отдельные источники звука, чтобы звуки не обрывали друг друга
        clickSource = CreateSource();
        hoverSource = CreateSource();
        panelSource = CreateSource();

        // Автоматически подключаем звуки ко всем кнопкам внутри этого Canvas
        foreach (Button b in GetComponentsInChildren<Button>(true))
        {
            if (b != resumeButton)
            {
                b.onClick.AddListener(PlayClick);
            }

            // Пиксельная заливка, рамка и ромбики при наведении
            b.gameObject.AddComponent<PixelButtonSkin>().Setup(buttonFillSprite, buttonFrameSprite);

            if (!b.TryGetComponent(out EventTrigger trigger))
            {
                trigger = b.gameObject.AddComponent<EventTrigger>();
            }

            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.PointerEnter;
            entry.callback.AddListener(_ => PlayHover());
            trigger.triggers.Add(entry);
        }
    }

    AudioSource CreateSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        return src;
    }

    void PlayFrom(AudioSource src, AudioClip clip, float startOffset, float volume)
    {
        if (clip == null) return;

        src.clip = clip;
        src.volume = volume * SettingsMenu.SfxVolume;
        src.time = Mathf.Clamp(startOffset, 0f, clip.length - 0.01f);
        src.Play();
    }

    void PlayClick() { PlayFrom(clickSource, clickSound, clickStartOffset, 1f); }
    void PlayHover() { PlayFrom(hoverSource, hoverSound, 0f, hoverVolume); }

    // Сбрасываем "выбранную" кнопку, иначе она остаётся подсвеченной
    // и перестаёт реагировать на наведение после повторного открытия окна
    void ClearSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !DeathScreen.IsShown)
        {
            // Esc сначала закрывает вложенные окна, и только потом саму паузу
            if (confirmPanel.activeSelf)
            {
                PlayClick();
                CloseConfirm();
                return;
            }

            if (settingsPanel.activeSelf)
            {
                PlayClick();
                CloseSettings();
                return;
            }

            TogglePause();
        }
    }

    public void TogglePause()
    {
        ClearSelection();

        isPaused = !isPaused;
        pausePanel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;

        PlayFrom(panelSource, isPaused ? pauseOpenSound : pauseCloseSound, 0f, 1f);
    }

    // Кнопка "Продолжить"
    public void Resume()
    {
        ClearSelection();

        isPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;

        PlayFrom(panelSource, pauseCloseSound, 0f, 1f);
    }

    // Кнопка "Настройки"
    public void OpenSettings()
    {
        ClearSelection();
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    // Кнопка "Назад" в настройках
    public void CloseSettings()
    {
        ClearSelection();
        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    // Кнопка "В главное меню" (открывает предупреждение)
    public void OpenConfirm()
    {
        ClearSelection();
        pausePanel.SetActive(false);
        confirmPanel.SetActive(true);
    }

    // Кнопка "Отмена" в предупреждении
    public void CloseConfirm()
    {
        ClearSelection();
        confirmPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    // Кнопка "Да, выйти" в предупреждении
    public void ExitToMainMenu()
    {
        Time.timeScale = 1f; // иначе главное меню загрузится замороженным
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // Slider громкости (On Value Changed), больше не используется:
    // громкостью теперь занимается SettingsMenu
    public void SetVolume(float value)
    {
        AudioListener.volume = value;
    }
}