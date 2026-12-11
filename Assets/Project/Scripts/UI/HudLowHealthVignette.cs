using UnityEngine;
using UnityEngine.UI;

// Красная виньетка по краям экрана: пульсирует в такт сердцу при малом здоровье
// и коротко вспыхивает при уроне.
[RequireComponent(typeof(Image))]
public class HudLowHealthVignette : MonoBehaviour
{
    public HudHealthBar healthBar;

    public Color color = new Color32(255, 30, 30, 255);
    [Range(0f, 1f)] public float lowBaseAlpha = 0.25f;   // постоянный красный фон при малом здоровье
    [Range(0f, 1f)] public float beatAlpha = 0.35f;      // добавка на каждом ударе сердца
    [Range(0f, 1f)] public float hitFlashAlpha = 0.5f;   // вспышка при уроне
    public float hitFlashDecay = 1.8f;                   // как быстро вспышка гаснет
    public float fadeSpeed = 10f;                        // плавность появления и исчезновения

    private Image image;
    private float flash;
    private float currentAlpha;

    void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = false;
        SetAlpha(0f);
    }

    void OnEnable()
    {
        if (healthBar != null) healthBar.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        if (healthBar != null) healthBar.Damaged -= OnDamaged;
    }

    void OnDamaged(int amount)
    {
        flash = hitFlashAlpha;
    }

    void Update()
    {
        if (healthBar == null) return;

        float target = 0f;
        if (healthBar.IsLow)
        {
            target = lowBaseAlpha + beatAlpha * healthBar.CurrentBeat;
        }

        flash = Mathf.MoveTowards(flash, 0f, hitFlashDecay * Time.unscaledDeltaTime);
        target = Mathf.Max(target, flash);

        currentAlpha = Mathf.Lerp(currentAlpha, target, 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime));
        SetAlpha(currentAlpha);
    }

    void SetAlpha(float a)
    {
        Color c = color;
        c.a = a;
        image.color = c;
    }
}