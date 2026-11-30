using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Добавляется на кнопки автоматически из PauseMenu.
// Рисует пиксельную заливку и рамку, при наведении красит рамку
// в голубой и показывает ромбики по бокам.
public class PixelButtonSkin : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    static readonly Color FrameNormal = new Color32(157, 183, 217, 150);
    static readonly Color FrameHover = new Color32(79, 195, 247, 255);
    static readonly Color MarkerColor = new Color32(79, 195, 247, 255);

    // Сколько единиц Canvas занимает один пиксель спрайта.
    // Если пиксели кажутся слишком крупными, поставь 2.
    const float PixelScale = 3f;

    Image frame;
    GameObject markerLeft;
    GameObject markerRight;

    public void Setup(Sprite fillSprite, Sprite frameSprite)
    {
        Image fill = GetComponent<Image>();
        if (fillSprite != null && fill != null)
        {
            fill.sprite = fillSprite;
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 1f / PixelScale;
        }

        if (frameSprite != null)
        {
            frame = CreateImage("Frame", frameSprite);
            RectTransform rt = (RectTransform)frame.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            frame.color = FrameNormal;
            frame.transform.SetAsFirstSibling(); // рамка под текстом
        }

        markerLeft = CreateMarker("MarkerLeft", 0f, 16f);
        markerRight = CreateMarker("MarkerRight", 1f, -16f);
        SetHover(false);
    }

    Image CreateImage(string objectName, Sprite sprite)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;

        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / PixelScale;
        }

        return img;
    }

    GameObject CreateMarker(string objectName, float anchorX, float offsetX)
    {
        Image img = CreateImage(objectName, null);
        img.color = MarkerColor;

        RectTransform rt = (RectTransform)img.transform;
        rt.anchorMin = new Vector2(anchorX, 0.5f);
        rt.anchorMax = new Vector2(anchorX, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(offsetX, 0f);
        rt.sizeDelta = new Vector2(10f, 10f);
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);

        return img.gameObject;
    }

    public void OnPointerEnter(PointerEventData eventData) { SetHover(true); }
    public void OnPointerExit(PointerEventData eventData) { SetHover(false); }

    // Если окно закрылось, пока курсор был на кнопке, сбрасываем подсветку
    void OnDisable() { SetHover(false); }

    void SetHover(bool on)
    {
        if (frame != null) frame.color = on ? FrameHover : FrameNormal;
        if (markerLeft != null) markerLeft.SetActive(on);
        if (markerRight != null) markerRight.SetActive(on);
    }
}