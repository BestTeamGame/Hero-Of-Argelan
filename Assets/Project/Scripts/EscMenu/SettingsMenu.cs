using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    const string MasterKey = "Settings.Master";
    const string MusicKey = "Settings.Music";
    const string SfxKey = "Settings.Sfx";
    const string FullscreenKey = "Settings.Fullscreen";
    const string ShakeKey = "Settings.ScreenShake";

    // Другие скрипты (музыка, эффекты, камера) могут читать эти значения
    public static float MusicVolume => PlayerPrefs.GetFloat(MusicKey, 1f);
    public static float SfxVolume => PlayerPrefs.GetFloat(SfxKey, 1f);
    public static bool ScreenShake => PlayerPrefs.GetInt(ShakeKey, 1) == 1;

    [Header("Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Value labels")]
    public TMP_Text masterValue;
    public TMP_Text musicValue;
    public TMP_Text sfxValue;

    [Header("Toggles")]
    public Toggle fullscreenToggle;
    public Toggle screenShakeToggle;

    void Awake()
    {
        // Общая громкость реально меняет звук в игре
        SetupSlider(masterSlider, masterValue, MasterKey, v => AudioListener.volume = v);
        // Музыка и эффекты пока только сохраняются, подключатся к аудио позже
        SetupSlider(musicSlider, musicValue, MusicKey, null);
        SetupSlider(sfxSlider, sfxValue, SfxKey, null);

        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            fullscreenToggle.onValueChanged.AddListener(on =>
            {
                Screen.fullScreen = on;
                PlayerPrefs.SetInt(FullscreenKey, on ? 1 : 0);
            });
        }

        if (screenShakeToggle != null)
        {
            screenShakeToggle.SetIsOnWithoutNotify(ScreenShake);
            screenShakeToggle.onValueChanged.AddListener(on =>
            {
                PlayerPrefs.SetInt(ShakeKey, on ? 1 : 0);
            });
        }
    }

    void SetupSlider(Slider slider, TMP_Text label, string key, System.Action<float> apply)
    {
        if (slider == null) return;

        float saved = PlayerPrefs.GetFloat(key, 1f);
        slider.SetValueWithoutNotify(saved);
        UpdateLabel(label, saved);
        if (apply != null) apply(saved);

        slider.onValueChanged.AddListener(v =>
        {
            PlayerPrefs.SetFloat(key, v);
            UpdateLabel(label, v);
            if (apply != null) apply(v);
        });
    }

    void UpdateLabel(TMP_Text label, float value)
    {
        if (label != null)
        {
            label.text = Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}