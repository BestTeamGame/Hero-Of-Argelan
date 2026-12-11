using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Универсальный слот HUD: иконка и (по желанию) число.
// Подходит для оружия, стрел и зелий.
public class HudItemSlot : MonoBehaviour
{
    public Image icon;
    public TMP_Text countText;                          // можно оставить пустым (оружие)
    [Range(0f, 1f)] public float emptyAlpha = 0.35f;    // иконка тускнеет, когда предметов 0

    private int count = -1;

    public void SetIcon(Sprite sprite)
    {
        if (icon == null) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    public void SetCount(int value)
    {
        count = value;
        if (countText != null) countText.text = value.ToString();

        if (icon != null)
        {
            Color c = icon.color;
            c.a = value > 0 ? 1f : emptyAlpha;
            icon.color = c;
        }
    }

    [ContextMenu("Тест: +1")]
    void TestPlus() { SetCount(Mathf.Max(0, count) + 1); }

    [ContextMenu("Тест: -1")]
    void TestMinus() { SetCount(Mathf.Max(0, count - 1)); }
}