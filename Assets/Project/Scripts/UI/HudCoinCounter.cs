using System.Collections;
using TMPro;
using UnityEngine;

// Счётчик монет для HUD. Когда монеты появятся в игре, достаточно
// вызывать SetCoins(общее количество). При прибавке число «подпрыгивает».
public class HudCoinCounter : MonoBehaviour
{
    public TMP_Text countText;

    private int coins;
    private Coroutine popRoutine;

    void Awake()
    {
        UpdateText();
    }

    public void SetCoins(int value)
    {
        bool increased = value > coins;
        coins = value;
        UpdateText();

        if (increased)
        {
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine());
        }
    }

    void UpdateText()
    {
        if (countText != null)
        {
            countText.text = coins.ToString();
        }
    }

    IEnumerator PopRoutine()
    {
        if (countText == null) yield break;

        Transform target = countText.transform;
        float duration = 0.2f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            // 0 -> 1 -> 0: число растёт и возвращается обратно
            float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            target.localScale = Vector3.one * (1f + 0.3f * k);
            yield return null;
        }

        target.localScale = Vector3.one;
        popRoutine = null;
    }

    // Пункт в меню «⋮» компонента, чтобы проверить счётчик в режиме Play
    [ContextMenu("Тест: +10 монет")]
    void TestAdd()
    {
        SetCoins(coins + 10);
    }
}