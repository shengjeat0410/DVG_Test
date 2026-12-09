using System.Globalization;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DialoguePresenter : MonoBehaviour
{
    [SerializeField] private Font dialogueFont;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.22f, 0.24f);
    [SerializeField, Min(0f)] private float glowRadius = 2f;
    [SerializeField, Min(1f)] private float charactersPerSecond = 32f;
    [SerializeField, Min(0f)] private float holdSeconds = 5f;

    private static readonly Vector2[] GlowDirections =
    {
        Vector2.up, Vector2.down, Vector2.left, Vector2.right,
        new Vector2(0.707f, 0.707f), new Vector2(-0.707f, 0.707f),
        new Vector2(0.707f, -0.707f), new Vector2(-0.707f, -0.707f)
    };

    private string line;
    private int[] textElementStarts;
    private float startedAt;
    private int visibleElements;
    private string visibleText;
    private GUIStyle labelStyle;

	private string queuedLine;

	public void ShowSequence(string first, string second)
	{
		if (string.IsNullOrWhiteSpace(first))
		{
			Show(second);
			return;
		}

		Show(first);
		queuedLine = second;
	}

	private void Update()
	{
		if (line != null && Time.time - startedAt >= LineDuration)
			Show(queuedLine);
	}

	private float LineDuration => textElementStarts.Length / Mathf.Max(1f, charactersPerSecond) + holdSeconds;

	public void Show(string message)
	{
		queuedLine = null;
		line = string.IsNullOrWhiteSpace(message) ? null : message;
		if (line == null)
            return;

        textElementStarts = StringInfo.ParseCombiningCharacters(line);
        startedAt = Time.time;
        visibleElements = 0;
        visibleText = string.Empty;
    }

    public float CharactersPerSecond => Mathf.Max(1f, charactersPerSecond);

    public bool HasActiveLine => line != null && Time.time - startedAt < LineDuration;

    private void OnGUI()
    {
        if (line == null || Time.timeScale == 0f)
            return;

        float rate = Mathf.Max(1f, charactersPerSecond);
        float elapsed = Time.time - startedAt;
        if (elapsed >= LineDuration)
            return;

        int count = Mathf.Min(textElementStarts.Length, 1 + Mathf.FloorToInt(elapsed * rate));
        if (count != visibleElements)
        {
            visibleElements = count;
            visibleText = count == textElementStarts.Length ? line : line.Substring(0, textElementStarts[count]);
        }

        DrawStyledText(visibleText);
    }

    public void DrawStyledText(string text, bool aboveDialogue = false)
    {
        if (string.IsNullOrEmpty(text))
            return;

        labelStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            richText = false,
            padding = new RectOffset(16, 16, 4, 4)
        };
        labelStyle.font = dialogueFont;
        labelStyle.fontSize = Mathf.Clamp(Screen.height / 33, 14, 34);
        float width = Screen.width * 0.72f;
        float height = Mathf.Max(Screen.height * 0.10f, labelStyle.fontSize * 2.6f);
        float bottom = Screen.height * 0.07f + (aboveDialogue ? height : 0f);
        Rect box = new Rect((Screen.width - width) * 0.5f, Screen.height - height - bottom, width, height);

        if (glowRadius > 0f && glowColor.a > 0f)
        {
            float radius = glowRadius * Mathf.Max(0.8f, labelStyle.fontSize / 24f);
            for (int ring = 2; ring >= 1; ring--)
            {
                Color halo = glowColor;
                halo.a *= ring == 1 ? 0.75f : 0.35f;
                labelStyle.normal.textColor = halo;
                foreach (Vector2 direction in GlowDirections)
                {
                    Rect offset = box;
                    offset.position += direction * (radius * ring * 0.6f);
                    GUI.Label(offset, text, labelStyle);
                }
            }
        }

		labelStyle.normal.textColor = textColor;
        GUI.Label(box, text, labelStyle);
    }
}
