
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class ContinueTextBlink : MonoBehaviour
{
    [Header("Blink Settings")]
    public float startDelay = 1f;
    public float blinkDuration = 2f;

    [Range(0f, 1f)]
    public float minAlpha = 0.2f;

    private TMP_Text continueText;
    private float elapsedTime;

    void Awake()
    {
        continueText = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        elapsedTime = 0f;
        continueText.alpha = 0f;
    }

    void Update()
    {
        elapsedTime += Time.unscaledDeltaTime;

        if (elapsedTime < startDelay)
        {
            continueText.alpha = 0f;
            return;
        }

        float time = elapsedTime - startDelay;

        float wave = (1f - Mathf.Cos(
            time * Mathf.PI * 2f /
            Mathf.Max(0.01f, blinkDuration)
        )) * 0.5f;

        float fadeIn = Mathf.Clamp01(time / 0.5f);

        continueText.alpha =
            Mathf.Lerp(minAlpha, 1f, wave) * fadeIn;
    }
}
