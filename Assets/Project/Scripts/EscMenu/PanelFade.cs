using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class PanelFade : MonoBehaviour
{
    public float duration = 0.15f;

    private CanvasGroup group;

    void OnEnable()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        StopAllCoroutines();
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        group.alpha = 0f;
        float t = 0f;

        while (t < duration)
        {
            // unscaledDeltaTime, потому что на паузе Time.timeScale = 0
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(t / duration);
            yield return null;
        }

        group.alpha = 1f;
    }
}