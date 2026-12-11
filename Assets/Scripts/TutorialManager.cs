using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text promptText;
    public TMP_Text subtitleText;
    public GameObject tickIcon;
    [SerializeField] private Sprite uncheckedBox;
    [SerializeField] private Sprite checkedBox;
    [SerializeField] private DialoguePresenter dialogue;

    [Header("Gameplay References")]
    public FlashlightToggle flashlight;
    public CatShadowMovement catShadow;
    public CatShadowAnimation catAnimation;
    [SerializeField] private CatShadowMovement crouchTutorialCat;

    [Header("Settings")]
    public float moveTimeNeeded = 1f;
    public float tickShowTime = 1f;
    [SerializeField, Min(1f)] private float catHintSeconds = 5f;
    [SerializeField, Min(0f)] private float subtitleSeconds = 5f;
    [SerializeField, Min(0.1f)] private float torchDiscoveryRange = 2f;
    [SerializeField, Min(1f)] private float rowSpacing = 36f;
    [SerializeField, Min(0.05f)] private float fadeSeconds = 0.35f;

    private enum Objective { Move, FindLight, Torch, Aim, Jump, Search, Wake, Crouch }

    private sealed class Row
    {
        public RectTransform Transform;
        public CanvasGroup Group;
        public float StartedAt;
        public TMP_Text Text;
        public Image Box;
        public float Offset;
        public float CompletedAt = -1f;
    }

    private readonly Dictionary<Objective, Row> objectives = new Dictionary<Objective, Row>();
    private readonly List<Row> rows = new List<Row>();
    private readonly Queue<(string Text, float Hold)> dialogueQueue = new Queue<(string, float)>();
    private Image boxTemplate;
    private Light torchLight;
    private Collider[] torchColliders;
    private bool openingLineFinished;
    private Vector2 textOrigin;
    private Vector2 boxOrigin;
    private float movedTime;
    private bool jumpStarted;
    private bool heardResponseStart;
    private float timeOutsideLight;
    private string line;
    private int[] letterStarts;
    private float lineStarted;
    private float lineEnds;
    private string visibleLine;
    private int visibleLetters;

    private const string TutorialSeenKey = "TutorialSeen";

    public static bool HasSeenTutorial => PlayerPrefs.GetInt(TutorialSeenKey, 0) != 0;

    public static void MarkTutorialSeen()
    {
        if (PlayerPrefs.GetInt(TutorialSeenKey, 0) != 0)
            return;

        PlayerPrefs.SetInt(TutorialSeenKey, 1);
        PlayerPrefs.Save();
    }

    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(TutorialSeenKey);
    }

    private EndingCutsceneTrigger openingDoor;
    private bool tutorialStarted;

    private void Start()
    {
        if (PlayerPrefs.GetInt(TutorialSeenKey, 0) != 0)
        {
            if (promptText != null)
                promptText.gameObject.SetActive(false);
            if (tickIcon != null)
                tickIcon.SetActive(false);
            if (subtitleText != null)
                subtitleText.text = string.Empty;

            enabled = false;
            return;
        }

        openingDoor = FindFirstObjectByType<EndingCutsceneTrigger>();
        if (dialogue == null)
            dialogue = FindFirstObjectByType<DialoguePresenter>();
        if (subtitleText != null)
            subtitleText.text = string.Empty;
        if (flashlight != null)
        {
            torchLight = flashlight.GetComponent<Light>();
            if (flashlight.torchModel != null)
                torchColliders = flashlight.torchModel.GetComponentsInChildren<Collider>();
            dialogueQueue.Enqueue(("It's so dark. I need something to light the way.", subtitleSeconds));
        }

        if (promptText != null && tickIcon != null)
        {
            boxTemplate = tickIcon.GetComponent<Image>();
            textOrigin = promptText.rectTransform.anchoredPosition;
            if (boxTemplate != null)
                boxOrigin = boxTemplate.rectTransform.anchoredPosition;
            promptText.gameObject.SetActive(false);
            tickIcon.SetActive(false);
        }

        AddObjective(Objective.Move, "WASD to move");
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;

        if (!tutorialStarted)
        {
            if (openingDoor != null && !openingDoor.OpeningDoorDialogueFinished)
                return;

            tutorialStarted = true;
            MarkTutorialSeen();
            AddObjective(Objective.Move, "WASD to move");
        }

        UpdateObjectives();
        UpdateRows();
        UpdateDialogue();
    }

    private void UpdateObjectives()
    {
        bool moving = Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0;
        bool hasTorch = flashlight != null && flashlight.HasFlashlight;
        if (moving)
            movedTime += Time.deltaTime;
        if (movedTime >= moveTimeNeeded)
            Complete(Objective.Move);

        if (!openingLineFinished)
        {
            if (flashlight != null && (lineEnds == 0f || Time.time < lineEnds)) return;
            openingLineFinished = true;
        }

        if (flashlight != null && (!hasTorch || objectives.ContainsKey(Objective.FindLight)))
        {
            AddObjective(Objective.FindLight, "Find something to light the way");
            if (hasTorch || IsNearTorch())
            {
                Complete(Objective.FindLight);
                if (!hasTorch)
                    AddObjective(Objective.Torch, "Press E to pick up the torch", "I should grab that torch...");
            }
        }

        if (!hasTorch) return;

        UpdateCrouchObjective();
        Complete(Objective.Torch);
        AddObjective(Objective.Aim, "Press L to light it, aim at cat", "I can light the way for the cat.");

        if (catAnimation == null || !catAnimation.isActiveAndEnabled)
        {
            catAnimation = FindFirstObjectByType<CatShadowAnimation>();
            if (catAnimation != null)
                catShadow = catAnimation.GetComponent<CatShadowMovement>();
        }

        if (catAnimation == null || !catAnimation.isActiveAndEnabled)
        {
            timeOutsideLight = 0f;
            return;
        }

        bool inLight = catAnimation.IsCatInLight();
        bool torchOn = torchLight != null && torchLight.isActiveAndEnabled;
        timeOutsideLight = torchOn && !inLight ? timeOutsideLight + Time.deltaTime : 0f;
        if (inLight)
        {
            Complete(Objective.Aim);
            AddObjective(Objective.Jump, "Move light to connect shadows", "Maybe I can bridge the shadows...");
            if (catAnimation.IsSleeping)
                AddObjective(Objective.Wake, "Press Space to wake the cat", "Aww, it fell asleep!  Time to wake it up!", catHintSeconds);
        }
        else if (timeOutsideLight >= 5f)
        {
            AddObjective(Objective.Search, "Press Space to call the cat", "Where’d it go? Maybe if I call, it’ll meow back.", catHintSeconds);
        }

        if (catShadow != null && objectives.ContainsKey(Objective.Jump))
        {
            jumpStarted |= catShadow.IsJumping;
            if (jumpStarted && !catShadow.IsJumping && catShadow.CurrentMoveSpeed > 0.2f)
                Complete(Objective.Jump);
        }

        if (objectives.ContainsKey(Objective.Search))
        {
            bool waiting = catAnimation.IsWaitingForMeow;
            if (heardResponseStart && !waiting)
                Complete(Objective.Search);
            heardResponseStart |= waiting;
        }

        if (!catAnimation.IsSleeping)
            Complete(Objective.Wake);
    }

    private void UpdateCrouchObjective()
    {
        PlayerMovement player = flashlight.playerMovement;
        if (player == null) return;

        if (crouchTutorialCat != null && crouchTutorialCat.isActiveAndEnabled && !crouchTutorialCat.IsTransitioning)
        {
            string key = player.crouchKey == KeyCode.LeftControl ? "Left Ctrl" : player.crouchKey.ToString();
            AddObjective(Objective.Crouch, $"Hold {key} to crouch",
                "If I crouch, the torch will sit lower and cast the shadow at a different angle.");
        }

        if (player.isCrouching)
            Complete(Objective.Crouch);
    }

    private bool IsNearTorch()
    {
        if (flashlight == null || flashlight.playerCamera == null || flashlight.torchModel == null)
            return false;

        Vector3 eyes = flashlight.playerCamera.transform.position;
        float range = Mathf.Min(torchDiscoveryRange, flashlight.pickupRange);
        float rangeSquared = range * range;
        if ((flashlight.torchModel.transform.position - eyes).sqrMagnitude <= rangeSquared)
            return true;

        if (torchColliders != null)
        {
            foreach (Collider collider in torchColliders)
            {
                if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy &&
                    collider.bounds.SqrDistance(eyes) <= rangeSquared)
                    return true;
            }
        }
        return false;
    }

    private void AddObjective(Objective objective, string text, string message = null, float? hold = null)
    {
        if (objectives.ContainsKey(objective)) return;

        var row = new Row { Offset = rows.Count * rowSpacing, StartedAt = Time.time };
        objectives.Add(objective, row);

        if (promptText != null && boxTemplate != null)
        {
            var container = new GameObject(text, typeof(RectTransform), typeof(CanvasGroup));
            container.layer = promptText.gameObject.layer;
            row.Transform = (RectTransform)container.transform;
            row.Transform.SetParent(promptText.transform.parent, false);
            row.Transform.anchorMin = row.Transform.anchorMax = row.Transform.pivot = new Vector2(0f, 1f);
            row.Transform.anchoredPosition = Vector2.down * row.Offset;
            row.Group = container.GetComponent<CanvasGroup>();
            row.Group.alpha = 0f;
            row.Group.blocksRaycasts = false;
            row.Text = Instantiate(promptText, row.Transform, false);
            row.Box = Instantiate(boxTemplate, row.Transform, false);
            row.Text.rectTransform.anchoredPosition = textOrigin;
            row.Box.rectTransform.anchoredPosition = boxOrigin;
            row.Text.text = text;
            row.Box.sprite = uncheckedBox;
            row.Text.gameObject.SetActive(true);
            row.Box.gameObject.SetActive(true);
            rows.Add(row);
        }

        if (!string.IsNullOrEmpty(message))
            dialogueQueue.Enqueue((message, hold ?? subtitleSeconds));
    }

    private void Complete(Objective objective)
    {
        if (!objectives.TryGetValue(objective, out Row row) || row.CompletedAt >= 0f) return;

        row.CompletedAt = Time.time;
        if (row.Box != null)
            row.Box.sprite = checkedBox;
    }

    private void UpdateRows()
    {
        for (int i = 0; i < rows.Count;)
        {
            Row row = rows[i];
            float fade = row.CompletedAt < 0f ? 0f :
                Mathf.Clamp01((Time.time - row.CompletedAt - tickShowTime) / fadeSeconds);
            if (fade >= 1f)
            {
                Destroy(row.Transform.gameObject);
                rows.RemoveAt(i);
                continue;
            }

            row.Group.alpha = Mathf.Min(1f - fade, Mathf.Clamp01((Time.time - row.StartedAt) / fadeSeconds));
            row.Offset = Mathf.MoveTowards(row.Offset, i * rowSpacing, rowSpacing * Time.deltaTime * 5f);
            row.Transform.anchoredPosition = Vector2.down * row.Offset;
            i++;
        }
    }

    private void UpdateDialogue()
    {
        if (line == null || Time.time >= lineEnds)
        {
            if (dialogueQueue.Count == 0)
            {
                line = null;
                if (dialogue == null && subtitleText != null)
                    subtitleText.text = string.Empty;
                return;
            }

            var entry = dialogueQueue.Dequeue();
            line = entry.Text;
            letterStarts = StringInfo.ParseCombiningCharacters(line);
            lineStarted = Time.time;
            lineEnds = lineStarted + letterStarts.Length / TypingRate + entry.Hold;
            visibleLetters = -1;
        }

        int count = Mathf.Min(letterStarts.Length, 1 + Mathf.FloorToInt((Time.time - lineStarted) * TypingRate));
        if (count == visibleLetters) return;

        visibleLetters = count;
        visibleLine = count == letterStarts.Length ? line : line.Substring(0, letterStarts[count]);
        if (dialogue == null && subtitleText != null)
            subtitleText.text = visibleLine;
    }

    private float TypingRate => dialogue != null ? dialogue.CharactersPerSecond : 32f;

    private void OnGUI()
    {
        if (dialogue != null && line != null && Time.timeScale != 0f)
            dialogue.DrawStyledText(visibleLine, dialogue.HasActiveLine);
    }
}
