using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Шкала для HUD (здоровье, мана и т.д.). Сама ничего не знает про игрока:
// ей достаточно вызвать SetHealth / SetValue (текущее, максимум).
public class HudHealthBar : MonoBehaviour
{
    [Header("Parts")]
    public RectTransform fill;   // основная заливка
    public RectTransform trail;  // светлый «хвост» (лежит под заливкой)
    public TMP_Text valueText;   // подпись вида 75/100

    [Header("Плавность")]
    public float fillSpeed = 1.5f;   // красная часть едет вниз со скоростью: доли шкалы в секунду
    public float countSpeed = 1f;    // число «крутится»: вся шкала за 1/это секунд
    public float trailDelay = 0.4f;  // пауза перед тем, как светлый хвост начнёт убывать
    public float trailSpeed = 1.5f;

    [Header("Всплывающее число (-25)")]
    public TMP_Text damageText;      // можно оставить пустым (например, у маны)
    public float damageDuration = 0.9f;
    public float damageFall = 50f;   // на сколько единиц число падает вниз
    public Color damageColor = new Color32(255, 90, 90, 255);
    public Color healColor = new Color32(120, 230, 140, 255);
    public bool showHeal = true;

    [Header("Удар: тряска, сжатие и вспышка")]
    public bool hitEffects = true;      // для маны лучше выключить
    public RectTransform shakeTarget;   // что трясём (оставь пустым: тогда сам объект)
    public float shakeDuration = 0.3f;
    public float shakeStrength = 8f;
    public Color flashColor = Color.white;

    [Header("Мало здоровья: сердцебиение")]
    public bool lowPulse = true;        // для маны лучше выключить
    [Range(0.05f, 0.6f)] public float lowThreshold = 0.3f;
    public Color lowColor = new Color32(255, 70, 70, 255);        // яркая фаза удара
    public Color lowDarkColor = new Color32(150, 30, 40, 255);    // тёмная фаза между ударами
    public float heartRate = 1.6f;      // «тук-тук» в секунду
    public float barPulseScale = 0.04f; // насколько вся шкала вздувается на ударе
    public float heartPulseScale = 0.5f;
    public Outline frameOutline;        // рамка, пульсирует красным (можно пусто)
    public Image frameImage;            // рамка-картинка поверх шкалы, тоже краснеет (можно пусто)
    public RectTransform icon;          // сердце, «бьётся» (можно пусто)

    // Для других HUD-эффектов (красная виньетка и т.д.)
    public bool IsLow { get; private set; }
    public float CurrentBeat { get; private set; }
    public event System.Action<int> Damaged;

    private int currentValue = 100;
    private int maxValue = 100;
    private float targetRatio = 1f;
    private float fillRatio = 1f;
    private float trailRatio = 1f;
    private float trailTimer;
    private float displayedValue = 100f;
    private int lastShown = -1;
    private int lastMaxShown = -1;
    private bool initialized;

    private Image fillImage;
    private Color fillBase;
    private Color frameBase;
    private Color frameImageBase = Color.white;
    private Vector3 iconBaseScale = Vector3.one;
    private Vector2 originPos;

    // Состояние эффектов удара
    private Vector2 shakeOffset;
    private Vector3 hitScale = Vector3.one;
    private float flashAmount;
    private Coroutine hitRoutine;

    // Состояние всплывающего числа
    private Vector2 damageStartPos;
    private Coroutine floatRoutine;
    private float floatAlpha;
    private int floatAmount;
    private bool floatIsHeal;

    void Awake()
    {
        if (shakeTarget == null) shakeTarget = transform as RectTransform;
        if (shakeTarget != null) originPos = shakeTarget.anchoredPosition;

        if (fill != null) fillImage = fill.GetComponent<Image>();
        if (fillImage != null) fillBase = fillImage.color;
        if (frameOutline != null) frameBase = frameOutline.effectColor;
        if (frameImage != null) frameImageBase = frameImage.color;
        if (icon != null) iconBaseScale = icon.localScale;

        if (damageText != null)
        {
            damageStartPos = damageText.rectTransform.anchoredPosition;
            damageText.alpha = 0f;
        }
    }

    void OnDisable()
    {
        // Если объект выключили посреди эффекта, возвращаем всё на место
        shakeOffset = Vector2.zero;
        hitScale = Vector3.one;
        flashAmount = 0f;
        hitRoutine = null;
        floatRoutine = null;
        floatAlpha = 0f;

        if (shakeTarget != null)
        {
            shakeTarget.anchoredPosition = originPos;
            shakeTarget.localScale = Vector3.one;
        }
        if (damageText != null) damageText.alpha = 0f;
    }

    // То же самое, что SetHealth, но название подходит для любой шкалы
    public void SetValue(int current, int max)
    {
        SetHealth(current, max);
    }

    public void SetHealth(int current, int max)
    {
        if (max <= 0) max = 1;
        current = Mathf.Clamp(current, 0, max);
        int previous = currentValue;
        currentValue = current;
        maxValue = max;
        float ratio = (float)current / max;

        // Первое значение просто показываем, без эффектов
        if (!initialized)
        {
            initialized = true;
            targetRatio = fillRatio = trailRatio = ratio;
            displayedValue = current;
            SetWidth(fill, fillRatio);
            SetWidth(trail, trailRatio);
            UpdateText();
            return;
        }

        int delta = current - previous;
        if (delta < 0)
        {
            int lost = -delta;
            trailTimer = trailDelay;
            if (hitEffects) PlayHit((float)lost / max);
            ShowFloating(lost, false);
            if (Damaged != null) Damaged(lost);
        }
        else if (delta > 0 && showHeal)
        {
            ShowFloating(delta, true);
        }

        targetRatio = ratio;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // Красная часть плавно едет к новому значению
        fillRatio = Mathf.MoveTowards(fillRatio, targetRatio, fillSpeed * dt);
        SetWidth(fill, fillRatio);

        // Светлый хвост ждёт и потом догоняет красную часть
        if (trailRatio < fillRatio)
        {
            trailRatio = fillRatio;
        }
        else if (trailRatio > fillRatio)
        {
            if (trailTimer > 0f) trailTimer -= dt;
            else trailRatio = Mathf.MoveTowards(trailRatio, fillRatio, trailSpeed * dt);
        }
        SetWidth(trail, trailRatio);

        // Число плавно «крутится»
        displayedValue = Mathf.MoveTowards(displayedValue, currentValue, maxValue * countSpeed * dt);
        UpdateText();

        UpdateVisuals();
    }

    void UpdateText()
    {
        if (valueText == null) return;

        int shown = Mathf.RoundToInt(displayedValue);
        if (shown != lastShown || maxValue != lastMaxShown)
        {
            lastShown = shown;
            lastMaxShown = maxValue;
            valueText.text = shown + "/" + maxValue;
        }
    }

    void UpdateVisuals()
    {
        IsLow = lowPulse && targetRatio > 0f && targetRatio <= lowThreshold;

        // Сердцебиение «тук-тук» и пауза
        float beat = 0f;
        if (IsLow)
        {
            float phase = Mathf.Repeat(Time.unscaledTime * heartRate, 1f);
            beat = Mathf.Clamp01(Bump(phase, 0f, 0.08f) + 0.75f * Bump(phase, 0.22f, 0.08f));
        }
        CurrentBeat = beat;

        // Заливка: обычный цвет, или тёмный<->яркий красный на ударах сердца, плюс белая вспышка при уроне
        if (fillImage != null)
        {
            Color c = IsLow ? Color.Lerp(lowDarkColor, lowColor, beat) : fillBase;
            fillImage.color = Color.Lerp(c, flashColor, flashAmount);
        }

        // Рамка пульсирует красным
        if (frameOutline != null)
        {
            Color target = Color.Lerp(frameBase, lowColor, beat);
            if (frameOutline.effectColor != target)
            {
                frameOutline.effectColor = target;
            }
        }

        // Рамка-картинка: серебро краснеет на ударах сердца
        if (frameImage != null)
        {
            frameImage.color = Color.Lerp(frameImageBase, lowColor, beat);
        }

        // Сердце «бьётся»
        if (icon != null)
        {
            icon.localScale = iconBaseScale * (1f + heartPulseScale * beat);
        }

        // Вся шкала: тряска + сжатие от удара и лёгкое вздутие на каждом ударе сердца
        if (shakeTarget != null)
        {
            shakeTarget.anchoredPosition = originPos + shakeOffset;
            shakeTarget.localScale = hitScale * (1f + barPulseScale * beat);
        }
    }

    // Колокол от 0 до 1 вокруг center (фаза зациклена: 0 и 1 это одно и то же)
    static float Bump(float x, float center, float width)
    {
        float d = Mathf.Abs(x - center);
        d = Mathf.Min(d, 1f - d);
        float k = d / width;
        return Mathf.Exp(-k * k);
    }

    void PlayHit(float lostRatio)
    {
        if (shakeTarget == null || !isActiveAndEnabled) return;

        float intensity = Mathf.Clamp(lostRatio * 5f, 0.5f, 1.6f);
        if (hitRoutine != null) StopCoroutine(hitRoutine);
        hitRoutine = StartCoroutine(HitRoutine(intensity));
    }

    IEnumerator HitRoutine(float intensity)
    {
        float t = 0f;
        while (t < shakeDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / shakeDuration);
            float e = (1f - k) * (1f - k); // быстро затухает

            shakeOffset = Random.insideUnitCircle * shakeStrength * intensity * e;
            // «Сжатие»: шкала чуть приплющивается по высоте и расширяется
            hitScale = new Vector3(1f + 0.05f * intensity * e, 1f - 0.12f * intensity * e, 1f);
            flashAmount = Mathf.Clamp01(e * intensity);

            yield return null;
        }

        shakeOffset = Vector2.zero;
        hitScale = Vector3.one;
        flashAmount = 0f;
        hitRoutine = null;
    }

    void ShowFloating(int amount, bool heal)
    {
        if (damageText == null || !isActiveAndEnabled) return;

        // Несколько ударов подряд складываем в одно число
        bool stillVisible = floatRoutine != null && floatAlpha > 0.35f && floatIsHeal == heal;
        floatAmount = stillVisible ? floatAmount + amount : amount;
        floatIsHeal = heal;

        damageText.text = (heal ? "+" : "-") + floatAmount;

        if (floatRoutine != null) StopCoroutine(floatRoutine);
        floatRoutine = StartCoroutine(FloatRoutine());
    }

    IEnumerator FloatRoutine()
    {
        RectTransform rt = damageText.rectTransform;
        Color baseColor = floatIsHeal ? healColor : damageColor;
        float t = 0f;

        while (t < damageDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / damageDuration);

            // Сначала короткий выскок вверх, потом падение вниз
            float y;
            if (k < 0.2f)
            {
                y = Mathf.Lerp(0f, 14f, k / 0.2f);
            }
            else
            {
                float f = (k - 0.2f) / 0.8f;
                y = Mathf.Lerp(14f, -damageFall, f * f);
            }

            float scale = Mathf.Lerp(1.4f, 1f, Mathf.Clamp01(k / 0.15f));
            float alpha = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;

            rt.anchoredPosition = damageStartPos + new Vector2(0f, y);
            rt.localScale = Vector3.one * scale;

            Color c = baseColor;
            c.a = alpha;
            damageText.color = c;
            floatAlpha = alpha;

            yield return null;
        }

        damageText.alpha = 0f;
        floatAlpha = 0f;
        floatRoutine = null;
    }

    // Меняем правый якорь: так заливка укорачивается без растяжения картинки
    static void SetWidth(RectTransform rt, float ratio)
    {
        if (rt == null) return;

        Vector2 max = rt.anchorMax;
        if (Mathf.Approximately(max.x, ratio)) return;

        max.x = ratio;
        rt.anchorMax = max;
    }

    // Пункты в меню «⋮» компонента, чтобы проверить шкалу в режиме Play
    [ContextMenu("Тест: -20")]
    void TestMinus() { SetHealth(currentValue - 20, maxValue); }

    [ContextMenu("Тест: +20")]
    void TestPlus() { SetHealth(currentValue + 20, maxValue); }

    [ContextMenu("Тест: мало (20%)")]
    void TestLow() { SetHealth(Mathf.RoundToInt(maxValue * 0.2f), maxValue); }

    [ContextMenu("Тест: полное")]
    void TestFull() { SetHealth(maxValue, maxValue); }
}