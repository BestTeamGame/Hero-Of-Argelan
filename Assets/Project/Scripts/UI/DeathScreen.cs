using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Мини-экран поражения: сообщение и выбор «Попробовать снова» / «В главное меню».
public class DeathScreen : MonoBehaviour
{
    // Пока экран открыт, меню паузы по Esc не открывается
    public static bool IsShown { get; private set; }

    public GameObject panel;                  // DeathPanel
    public string mainMenuSceneName = "MainMenu";
    public float showDelay = 1.5f;            // пауза, чтобы доиграла анимация смерти

    private bool triggered;

    void Awake()
    {
        IsShown = false;
        if (panel != null) panel.SetActive(false);
    }

    public void Show()
    {
        if (triggered) return;
        triggered = true;
        StartCoroutine(ShowRoutine());
    }

    IEnumerator ShowRoutine()
    {
        // Реальное время: анимация смерти успевает доиграть
        yield return new WaitForSecondsRealtime(showDelay);

        IsShown = true;
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    // Кнопка «Попробовать снова»
    public void Retry()
    {
        Time.timeScale = 1f;
        IsShown = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Кнопка «В главное меню»
    public void ToMainMenu()
    {
        Time.timeScale = 1f;
        IsShown = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    [ContextMenu("Тест: показать экран поражения")]
    void TestShow()
    {
        Show();
    }
}