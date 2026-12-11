using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Reusable skip button for cutscenes. Hold key or click to skip.
/// Follows main menu button styling (dark blue background, white text).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class CutsceneSkipButton : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Seconds to hold key before skipping")]
    public float holdDuration = 1f;
    [Tooltip("Seconds before button fades in")]
    public float fadeInDelay = 0.5f;
    [Tooltip("Fade in duration")]
    public float fadeInDuration = 0.3f;
    [Tooltip("Key to hold for skip")]
    public KeyCode skipKey = KeyCode.Space;
    [Tooltip("Allow clicking the button to skip immediately")]
    public bool allowClickToSkip = true;

    [Header("References (auto-created if null)")]
    public Image backgroundImage;
    public TextMeshProUGUI labelText;
    public Image fillRing; // Optional: circular fill for hold progress

    [Header("Events")]
    public System.Action onSkip;

    private CanvasGroup canvasGroup;
    private Button button;
    private bool isHolding;
    private float holdStartTime;
    private bool hasFadedIn;
    private float spawnTime;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // Auto-create UI if not assigned
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
        if (labelText == null) labelText = GetComponentInChildren<TextMeshProUGUI>();

        button = GetComponent<Button>();
        if (button != null && allowClickToSkip)
            button.onClick.AddListener(() => onSkip?.Invoke());
    }

    private void OnEnable()
    {
        spawnTime = Time.unscaledTime;
        hasFadedIn = false;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Start()
    {
        // Apply main menu button styling
        if (backgroundImage != null)
        {
            backgroundImage.color = new Color(0.16f, 0.24f, 0.38f, 1f); // Main menu button color
        }
        if (labelText != null)
        {
            labelText.text = "HOLD SPACE TO SKIP";
            labelText.fontSize = 20;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.color = Color.white;
            labelText.raycastTarget = false;
        }
        if (fillRing != null)
            fillRing.fillAmount = 0f;
    }

    private void Update()
    {
        // Fade in after delay (using local timer, not Time.unscaledTime)
        if (!hasFadedIn && Time.unscaledTime - spawnTime >= fadeInDelay)
        {
            hasFadedIn = true;
            StartCoroutine(FadeIn());
        }

        // Handle hold input
        bool keyHeld = Input.GetKey(skipKey);

        if (keyHeld && !isHolding)
        {
            isHolding = true;
            holdStartTime = Time.unscaledTime;
        }
        else if (!keyHeld && isHolding)
        {
            isHolding = false;
            UpdateFill(0f);
        }

        if (isHolding)
        {
            float elapsed = Time.unscaledTime - holdStartTime;
            float progress = Mathf.Clamp01(elapsed / holdDuration);
            UpdateFill(progress);

            if (progress >= 1f)
            {
                isHolding = false;
                onSkip?.Invoke();
            }
        }
    }

    private IEnumerator FadeIn()
    {
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private void UpdateFill(float progress)
    {
        if (fillRing != null)
        {
            fillRing.fillAmount = progress;
        }
        if (labelText != null)
        {
            if (isHolding && progress > 0f && progress < 1f)
            {
                float remaining = holdDuration * (1f - progress);
                labelText.text = $"SKIPPING IN {remaining:F1}s";
            }
            else if (!isHolding)
            {
                labelText.text = "HOLD SPACE TO SKIP";
            }
        }
    }

    /// <summary>
    /// Creates a skip button at bottom-right of the given canvas.
    /// </summary>
    public static CutsceneSkipButton Create(Canvas canvas, System.Action onSkip, float holdDuration = 1f, float fadeInDelay = 0.5f, KeyCode skipKey = KeyCode.Space, bool allowClickToSkip = true)
    {
        var go = new GameObject("Cutscene Skip Button", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
        go.transform.SetParent(canvas.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-30f, 30f); // 30px from bottom-right
        rect.sizeDelta = new Vector2(240f, 56f);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(0.16f, 0.24f, 0.38f, 1f);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;

        // Label
        var labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGO.transform.SetParent(rect, false);
        var label = labelGO.GetComponent<TextMeshProUGUI>();
        label.text = "HOLD SPACE TO SKIP";
        label.fontSize = 20;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

        // Optional fill ring (circular progress)
        var fillGO = new GameObject("Fill Ring", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(rect, false);
        var fill = fillGO.GetComponent<Image>();
        fill.color = new Color(1f, 0.85f, 0.3f, 1f); // Gold accent
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = 0;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;
        var fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);

        var skipButton = go.AddComponent<CutsceneSkipButton>();
        skipButton.backgroundImage = bg;
        skipButton.labelText = label;
        skipButton.fillRing = fill;
        skipButton.holdDuration = holdDuration;
        skipButton.fadeInDelay = fadeInDelay;
        skipButton.skipKey = skipKey;
        skipButton.allowClickToSkip = allowClickToSkip;
        skipButton.onSkip = onSkip;

        return skipButton;
    }
}