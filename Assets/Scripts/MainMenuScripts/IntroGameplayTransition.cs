using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class IntroGameplayTransition : MonoBehaviour
{
    public static void Begin(string sceneName, TextMeshProUGUI dialogueTemplate)
    {
        var overlay = new GameObject("Intro Gameplay Transition", typeof(Canvas),
            typeof(CanvasGroup), typeof(GraphicRaycaster));
        DontDestroyOnLoad(overlay);

        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var sourceScaler = dialogueTemplate != null
            ? dialogueTemplate.GetComponentInParent<CanvasScaler>(true)
            : null;
        if (sourceScaler != null)
        {
            var scaler = overlay.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = sourceScaler.uiScaleMode;
            scaler.scaleFactor = sourceScaler.scaleFactor;
            scaler.referencePixelsPerUnit = sourceScaler.referencePixelsPerUnit;
            scaler.referenceResolution = sourceScaler.referenceResolution;
            scaler.screenMatchMode = sourceScaler.screenMatchMode;
            scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
            scaler.physicalUnit = sourceScaler.physicalUnit;
            scaler.fallbackScreenDPI = sourceScaler.fallbackScreenDPI;
            scaler.defaultSpriteDPI = sourceScaler.defaultSpriteDPI;
        }

        var black = new GameObject("Black Screen", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(overlay.transform, false);
        var background = black.GetComponent<Image>();
        background.color = Color.black;
        Stretch(background.rectTransform, Vector2.zero, Vector2.one);

        var label = dialogueTemplate != null
            ? Instantiate(dialogueTemplate, overlay.transform, false)
            : CreateDefaultLabel(overlay.transform);
        label.gameObject.SetActive(true);
        label.enabled = true;
        label.raycastTarget = false;

        var transition = overlay.AddComponent<IntroGameplayTransition>();
        transition.StartCoroutine(transition.RevealGameplay(sceneName, overlay.GetComponent<CanvasGroup>(), label));
    }

    private IEnumerator RevealGameplay(string sceneName, CanvasGroup overlay, TMP_Text label)
    {
        Time.timeScale = 0f;
        var load = SceneManager.LoadSceneAsync(sceneName);
        label.maxVisibleCharacters = 0;
        label.ForceMeshUpdate();
        int characterCount = label.textInfo.characterCount;
        const float charactersPerSecond = 35f;
        float typingStart = Time.realtimeSinceStartup;
        while (label.maxVisibleCharacters < characterCount)
        {
            yield return null;
            float elapsed = Time.realtimeSinceStartup - typingStart;
            label.maxVisibleCharacters = Mathf.Min(characterCount, Mathf.FloorToInt(elapsed * charactersPerSecond));
        }

        yield return new WaitForSecondsRealtime(1.25f);

        label.enabled = false;
        yield return load;
        yield return null;

        const float fadeDuration = 0.7f;
        for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            overlay.alpha = 1f - elapsed / fadeDuration;
            yield return null;
        }

        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    public static TextMeshProUGUI CreateDefaultLabel(Transform parent)
    {
        var dialogue = new GameObject("Opening Dialogue", typeof(RectTransform), typeof(TextMeshProUGUI));
        dialogue.transform.SetParent(parent, false);
        var label = dialogue.GetComponent<TextMeshProUGUI>();
        label.text = "I need to get my test paper before Mom gets home.";
        label.fontSize = 32;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        Stretch(label.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.28f));
        return label;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
