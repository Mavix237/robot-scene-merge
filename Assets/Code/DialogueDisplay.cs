using UnityEngine;
using System.Collections;
using TMPro;

// Attach to the Status GameObject (or any world-space TextMeshPro).
// Call Show(text) to reveal text with a typewriter effect, then auto-fade.
public class DialogueDisplay : MonoBehaviour
{
    public static DialogueDisplay Instance { get; private set; }

    [Header("References")]
    public TMP_Text label;

    [Header("Typewriter")]
    [Tooltip("Characters revealed per second")]
    public float charsPerSecond = 28f;

    [Header("Timing")]
    [Tooltip("Seconds to hold full text before fading out")]
    public float holdDuration = 2.5f;
    [Tooltip("Fade out duration in seconds")]
    public float fadeDuration = 0.6f;

    Coroutine current;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (label == null) label = GetComponent<TMP_Text>();
        SetAlpha(0f);
    }

    public void Show(string text)
    {
        if (current != null) StopCoroutine(current);
        current = StartCoroutine(DisplaySequence(text));
    }

    public void Hide()
    {
        if (current != null) StopCoroutine(current);
        current = StartCoroutine(FadeOut());
    }

    IEnumerator DisplaySequence(string text)
    {
        // Instantly clear and make visible
        label.text = "";
        SetAlpha(1f);

        // Typewriter reveal
        float interval = 1f / charsPerSecond;
        for (int i = 1; i <= text.Length; i++)
        {
            label.text = text.Substring(0, i);
            yield return new WaitForSeconds(interval);
        }

        // Hold
        yield return new WaitForSeconds(holdDuration);

        // Fade out
        yield return StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float start   = label.color.a;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetAlpha(Mathf.Lerp(start, 0f, elapsed / fadeDuration));
            yield return null;
        }

        SetAlpha(0f);
        label.text = "";
    }

    void SetAlpha(float a)
    {
        Color c = label.color;
        c.a = a;
        label.color = c;
    }
}
