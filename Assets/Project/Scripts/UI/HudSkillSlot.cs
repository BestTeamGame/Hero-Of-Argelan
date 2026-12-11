using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Слот активного скилла: тёмная радиальная заливка кулдауна, секунды
// и вспышка, когда скилл снова готов.
public class HudSkillSlot : MonoBehaviour
{
    public Image icon;
    public Image cooldownSweep;   // Image Type Filled, Radial 360
    public TMP_Text timerText;
    public Image readyFlash;      // белая вспышка (можно оставить пустым)
    public float flashDuration = 0.35f;

    private float flash;
    private bool onCooldown;

    void Awake()
    {
        SetCooldown(0f, 1f);
        SetFlashAlpha(0f);
    }

    public void SetSkill(Sprite sprite)
    {
        if (icon == null) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    // remaining = сколько секунд осталось, total = полный кулдаун
    public void SetCooldown(float remaining, float total)
    {
        bool now = remaining > 0f && total > 0f;

        if (cooldownSweep != null)
        {
            cooldownSweep.enabled = now;
            if (now) cooldownSweep.fillAmount = Mathf.Clamp01(remaining / total);
        }

        if (timerText != null)
        {
            timerText.enabled = now;
            if (now)
            {
                timerText.text = remaining >= 10f
                    ? Mathf.CeilToInt(remaining).ToString()
                    : remaining.ToString("0.0");
            }
        }

        if (onCooldown && !now) flash = flashDuration; // скилл снова готов
        onCooldown = now;
    }

    void Update()
    {
        if (flash <= 0f) return;

        flash -= Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(flash / flashDuration);
        SetFlashAlpha(k);
        transform.localScale = Vector3.one * (1f + 0.15f * k);
    }

    void SetFlashAlpha(float a)
    {
        if (readyFlash == null) return;
        Color c = readyFlash.color;
        c.a = a;
        readyFlash.color = c;
    }

    [ContextMenu("Тест: кулдаун 5 сек")]
    void TestCooldown()
    {
        StopAllCoroutines();
        StartCoroutine(TestRoutine());
    }

    IEnumerator TestRoutine()
    {
        float total = 5f;
        float t = total;
        while (t > 0f)
        {
            SetCooldown(t, total);
            t -= Time.unscaledDeltaTime;
            yield return null;
        }
        SetCooldown(0f, total);
    }
}