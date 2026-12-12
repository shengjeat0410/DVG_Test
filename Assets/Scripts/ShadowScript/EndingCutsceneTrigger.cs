using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider2D))]
public class EndingCutsceneTrigger : MonoBehaviour
{
    [Header("References")]
    public CatShadowMovement cat;
    public VideoPlayer videoPlayer;

    [Header("Disable During Video")]
    public MonoBehaviour[] disableDuringVideo;

    [Header("Debug")]
    [SerializeField] private bool triggered;
    [SerializeField] private bool catInsideTrigger;

    private BoxCollider2D triggerBox;
    [SerializeField] private GameObject floatingKey;
    [SerializeField] private string cutsceneEndDialogue = "The cat left a key by the door.";
    [SerializeField] private ShadowProjection finalPlatform;
    private Renderer floatingKeyRenderer;
    private BoxCollider2D catCollider;
    private bool[] previousStates;
    private bool playingEnding;
    private TimerSystem timer;
    private bool timerWasEnabled;
    private bool timerTextWasEnabled;
    private bool gemTextWasEnabled;
    [SerializeField] private GameObject[] hudDuringGameplay = System.Array.Empty<GameObject>();
    private bool[] hudWasActive;

    void Start()
    {
        triggerBox = GetComponent<BoxCollider2D>();
        if (cat != null && cat.flashlight != null)
            flashlightPickup = cat.flashlight.GetComponent<FlashlightToggle>();

        floatingKeyRenderer = floatingKey.GetComponentInChildren<Renderer>(true);
        if (cat != null)
            catCollider = cat.GetComponent<BoxCollider2D>();
        if (endingKey != null)
            endingKey.SetActive(false);

        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.errorReceived += OnVideoError;
            videoPlayer.Prepare();
        }
    }

    void Update()
    {
        interactionPrompt = null;
        if (playingEnding || Time.timeScale == 0f) return;
        UpdateLockedDoorInteraction();
        UpdateEndingInteraction();
        UpdatePaperPickup();
        UpdatePaperDisposal();
        if (paperDiscarded && returnHomeResult != null && PlayerInsideLivingRoom())
        {
            paperDiscarded = false;
            returnHomeResult.CompleteLevelWithFade();
        }

    }

    void LateUpdate()
    {
        if (playingEnding || Time.timeScale == 0f)
        {
            UpdateInteractionPromptView();
            return;
        }
        if (!interactionPrompt.HasValue && gemHunt != null &&
            gemHunt.TryGetPickupPrompt(out Vector3 gemPrompt) && OfferInteraction(gemPrompt))
            gemHunt.CollectTarget();

        UpdateInteractionPromptView();

        if (triggered || cat == null || videoPlayer == null)
            return;

        if (!cat.isActiveAndEnabled || cat.IsJumping || cat.IsTransitioning)
        {
            catInsideTrigger = false;
            return;
        }

        Vector3 localCenter = transform.InverseTransformPoint(cat.transform.position);
        Vector2 difference = (Vector2)localCenter - triggerBox.offset;
        Vector2 halfSize = triggerBox.size * 0.5f;
        catInsideTrigger = Mathf.Abs(localCenter.z) <= 0.25f &&
            Mathf.Abs(difference.x) <= halfSize.x && Mathf.Abs(difference.y) <= halfSize.y;

        if (floatingKey != null)
            catInsideTrigger = catInsideTrigger && IsTouchingFloatingKey(localCenter);

        if (finalPlatform != null)
            catInsideTrigger = cat.SupportingShadow == finalPlatform;

        if (catInsideTrigger)
        {
            PlayEnding();
        }
    }

    private bool IsTouchingFloatingKey(Vector3 catCenter)
    {
        Light light = cat.flashlight;
        if (!floatingKey.activeInHierarchy || floatingKeyRenderer == null || catCollider == null ||
            light == null || !light.isActiveAndEnabled || Mathf.Abs(catCenter.z) > 0.25f)
            return false;

        // The window silhouette uses the flashlight as its projection origin.
        Vector3 keyCenter = floatingKeyRenderer.bounds.center;
        Vector3 fromLight = keyCenter - light.transform.position;
        Vector3 direction = fromLight.normalized;
        float coneLimit = Mathf.Cos(light.spotAngle * 0.5f * Mathf.Deg2Rad);
        if (Vector3.Dot(light.transform.forward, direction) < coneLimit)
            return false;

        Plane goalPlane = new Plane(transform.forward, transform.position);
        Ray projection = new Ray(light.transform.position, direction);
        if (!goalPlane.Raycast(projection, out float distance) || distance > light.range)
            return false;

        Vector3 keyOnWindow = transform.InverseTransformPoint(projection.GetPoint(distance));
        Vector3 bodyCenter = transform.InverseTransformPoint(cat.transform.TransformPoint(catCollider.offset));
        Vector2 difference = (Vector2)(keyOnWindow - bodyCenter);
        Vector2 halfBody = catCollider.size * 0.5f;
        return Mathf.Abs(difference.x) <= halfBody.x && Mathf.Abs(difference.y) <= halfBody.y;
    }

    void PlayEnding()
    {
        triggered = true;
        playingEnding = true;

        previousStates = new bool[disableDuringVideo.Length];

        for (int i = 0; i < disableDuringVideo.Length; i++)
        {
            if (disableDuringVideo[i] != null)
            {
                previousStates[i] = disableDuringVideo[i].enabled;
                disableDuringVideo[i].enabled = false;
            }
        }

        timer = FindFirstObjectByType<TimerSystem>();
        if (timer != null)
        {
            timerWasEnabled = timer.enabled;
            timer.enabled = false;
            timerTextWasEnabled = HideCounter(timer.timerText);
        }

        gemTextWasEnabled = HideCounter(gemHunt != null ? gemHunt.GemCounterText : null);
        hudWasActive = new bool[hudDuringGameplay.Length];
        for (int i = 0; i < hudDuringGameplay.Length; i++)
        {
            var item = hudDuringGameplay[i];
            if (item == null)
                continue;

            hudWasActive[i] = item.activeSelf;
            item.SetActive(false);
        }

        videoPlayer.Play();
    }

    private static bool HideCounter(TMPro.TMP_Text counter)
    {
        if (counter == null)
            return false;

        bool wasEnabled = counter.enabled;
        counter.enabled = false;
        return wasEnabled;
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        if (playingEnding)
            OnVideoFinished(source);
    }

    void OnVideoFinished(VideoPlayer source)
    {
        if (!playingEnding) return;
        playingEnding = false;
        source.Stop();

        for (int i = 0; i < disableDuringVideo.Length; i++)
        {
            if (disableDuringVideo[i] != null)
            {
                disableDuringVideo[i].enabled = previousStates[i];
            }
        }

        if (timer != null)
        {
            timer.enabled = timerWasEnabled;
            if (timer.timerText != null)
                timer.timerText.enabled = timerTextWasEnabled;
        }

        if (gemHunt != null && gemHunt.GemCounterText != null)
            gemHunt.GemCounterText.enabled = gemTextWasEnabled;

        if (cat != null)
            cat.gameObject.SetActive(false);

        if (floatingKey != null)
            floatingKey.SetActive(false);

        for (int i = 0; i < hudDuringGameplay.Length; i++)
        {
            if (hudDuringGameplay[i] != null)
                hudDuringGameplay[i].SetActive(hudWasActive[i]);
        }

        cutsceneFinished = true;
        if (endingKey != null)
            endingKey.SetActive(true);

        if (dialoguePresenter != null)
            dialoguePresenter.Show(cutsceneEndDialogue);

        Debug.Log("Ending cutscene completed.");
    }

    [Header("Ending Key and Door")]
    [SerializeField] private Transform player;
    [SerializeField] private GameObject endingKey;
    [SerializeField] private MeshRenderer endingDoor;
    [SerializeField] private Transform endingDoorKnob;
    [SerializeField] private AudioClip doorUnlockSound;

    [SerializeField] private AudioClip lockedDoorSound;
    [SerializeField] private string lockedDoorDialogue = "I forgot my key. The cat is in the house. Let's get his help.";

    private bool triedLockedDoor;
    private DialoguePresenter openingDialoguePresenter;

    public bool OpeningDoorDialogueFinished =>
        TutorialManager.HasSeenTutorial || player == null || endingDoor == null || cutsceneFinished ||
        (triedLockedDoor && (openingDialoguePresenter == null || !openingDialoguePresenter.HasActiveLine));

    private void UpdateLockedDoorInteraction()
    {
        if (TutorialManager.HasSeenTutorial || triggered || triedLockedDoor || player == null || endingDoor == null)
            return;

        Bounds doorBounds = endingDoor.bounds;
        if (doorBounds.SqrDistance(player.position) > 2.25f ||
            !OfferInteraction(doorBounds.center + doorPromptOffset))
            return;

        triedLockedDoor = true;
        AudioClip sound = lockedDoorSound != null ? lockedDoorSound : doorUnlockSound;
        if (sound != null)
            AudioSource.PlayClipAtPoint(sound, doorBounds.center);

        openingDialoguePresenter = dialoguePresenter;
        if (openingDialoguePresenter != null)
            openingDialoguePresenter.Show(lockedDoorDialogue);
    }

    private bool cutsceneFinished;
    private bool hasEndingKey;
    private bool doorUnlocked;

    private void UpdateEndingInteraction()
    {
        if (!cutsceneFinished || doorUnlocked || player == null ||
            endingKey == null || endingDoor == null || Time.timeScale == 0f)
            return;

        if (!hasEndingKey)
        {
            if (Vector3.Distance(player.position, endingKey.transform.position) <= 1.25f &&
                OfferInteraction(endingKey.transform.position + doorKeyPromptOffset))
            {
                hasEndingKey = true;
                endingKey.SetActive(false);
            }
            return;
        }

        Bounds doorBounds = endingDoor.bounds;
        if (Vector3.Distance(player.position, doorBounds.ClosestPoint(player.position)) > 1.5f)
            return;

        if (!OfferInteraction(doorBounds.center + doorPromptOffset))
            return;

        doorUnlocked = true;
        hasEndingKey = false;
        if (doorUnlockSound != null)
            AudioSource.PlayClipAtPoint(doorUnlockSound, doorBounds.center);

        StartCoroutine(SwingEndingDoor(doorBounds));
    }

    private System.Collections.IEnumerator SwingEndingDoor(Bounds doorBounds)
    {
        Transform panel = endingDoor.transform;
        if (endingDoorKnob != null)
            endingDoorKnob.SetParent(panel, true);
        Vector3 outside = endingKey.transform.position - doorBounds.center;
        outside.y = 0f;

        // The closed door is aligned to the house. Its thinnest horizontal axis faces outside.
        outside = doorBounds.extents.x < doorBounds.extents.z
            ? Vector3.right * Mathf.Sign(outside.x)
            : Vector3.forward * Mathf.Sign(outside.z);
        Vector3 hingeSide = Vector3.Cross(outside, Vector3.up);
        float halfWidth = Mathf.Abs(Vector3.Dot(doorBounds.extents, hingeSide));
        Vector3 hinge = doorBounds.center + hingeSide * halfWidth;
        Vector3 closedOffset = panel.position - hinge;
        Quaternion closedRotation = panel.rotation;
        const float swingDuration = 0.8f;

        for (float elapsed = 0f; elapsed < swingDuration; elapsed += Time.deltaTime)
        {
            float angle = Mathf.SmoothStep(0f, 90f, elapsed / swingDuration);
            Quaternion turn = Quaternion.AngleAxis(angle, Vector3.up);
            panel.SetPositionAndRotation(hinge + turn * closedOffset, turn * closedRotation);
            yield return null;
        }

        Quaternion openTurn = Quaternion.AngleAxis(90f, Vector3.up);
        panel.SetPositionAndRotation(hinge + openTurn * closedOffset, openTurn * closedRotation);
    }

    [Header("Test Paper")]
    [SerializeField] private Transform testPaper;
    [SerializeField] private DialoguePresenter dialoguePresenter;
    [SerializeField] private string paperDialogue = "My test paper... How did it end up here?";

    [SerializeField] private Transform rubbishPile;
    [SerializeField] private string paperDisposalDialogue = "I should take this outside and throw it on the rubbish pile.";

    private bool paperPickedUp;
    public bool HasPickedUpPaper => paperPickedUp;
    private bool paperHeld;
    private bool paperDiscarded;
    [SerializeField] private ResultSystem returnHomeResult;
    [SerializeField] private Bounds livingRoomArrival = new Bounds(
        new Vector3(-0.528f, 1f, -14.149f), new Vector3(3f, 3f, 2.4f));
    [SerializeField] private string returnHomeDialogue = "Let’s go home and wait for Mom.";

    private void UpdatePaperPickup()
    {
        if (!doorUnlocked || paperPickedUp || testPaper == null || Time.timeScale == 0f)
            return;

        Camera view = Camera.main;
        if (view == null)
            return;

        Transform eyes = view.transform;
        Vector3 toPaper = testPaper.position - eyes.position;
        if (toPaper.sqrMagnitude > 2.6f * 2.6f ||
            Vector3.Dot(eyes.forward, toPaper.normalized) < 0.92f ||
            Physics.Linecast(eyes.position, testPaper.position, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            return;

        if (!OfferInteraction(testPaper.position + testPaperPromptOffset))
            return;

        paperPickedUp = true;
        StartCoroutine(RaiseTestPaper(eyes));
    }

    private System.Collections.IEnumerator RaiseTestPaper(Transform eyes)
    {
        testPaper.SetParent(eyes, true);
        Vector3 startPosition = testPaper.localPosition;
        Quaternion startRotation = testPaper.localRotation;
        Vector3 handPosition = new Vector3(-0.16f, -0.135f, 0.56f);
        Quaternion handRotation = Quaternion.Euler(12f, -8f, -10f);
        const float duration = 0.55f;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            testPaper.localPosition = Vector3.Lerp(startPosition, handPosition, progress);
            testPaper.localRotation = Quaternion.Slerp(startRotation, handRotation, progress);
            yield return null;
        }

        testPaper.localPosition = handPosition;
        testPaper.localRotation = handRotation;
        paperHeld = true;
        if (dialoguePresenter != null)
            dialoguePresenter.ShowSequence(paperDialogue, paperDisposalDialogue);
    }

    private void UpdatePaperDisposal()
    {
        if (!paperHeld || rubbishPile == null || player == null || Time.timeScale == 0f)
            return;

        MeshRenderer[] meshes = rubbishMeshes ??= rubbishPile.GetComponentsInChildren<MeshRenderer>();
        if (meshes.Length == 0)
            return;

        Bounds pileBounds = meshes[0].bounds;
        foreach (Renderer mesh in meshes)
            pileBounds.Encapsulate(mesh.bounds);

        if (Vector3.Distance(player.position, pileBounds.ClosestPoint(player.position)) > 1.6f)
            return;

        if (!OfferInteraction(new Vector3(pileBounds.center.x, pileBounds.max.y, pileBounds.center.z) + rubbishPilePromptOffset))
            return;

        paperHeld = false;
        Vector3 landingPoint = pileBounds.center;
        landingPoint.y = pileBounds.max.y;
        StartCoroutine(ThrowTestPaper(landingPoint));
    }

    private System.Collections.IEnumerator ThrowTestPaper(Vector3 landingPoint)
    {
        testPaper.SetParent(null, true);
        Vector3 start = testPaper.position;
        Quaternion startRotation = testPaper.rotation;
        Quaternion landingRotation = Quaternion.Euler(90f, 0f, 20f);
        const float duration = 0.45f;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            Vector3 position = Vector3.Lerp(start, landingPoint, progress);
            position.y += 2f * progress * (1f - progress);
            testPaper.SetPositionAndRotation(position, Quaternion.Slerp(startRotation, landingRotation, progress));
            yield return null;
        }

        testPaper.gameObject.SetActive(false);
        paperDiscarded = true;
        if (dialoguePresenter != null)
            dialoguePresenter.Show(returnHomeDialogue);
    }

    private Vector3? interactionPrompt;
    private FlashlightToggle flashlightPickup;
    [SerializeField] private CourtyardGemHunt gemHunt;
    [Header("Floating E Positions")]
    [SerializeField] private RectTransform interactionPromptView;
    [SerializeField] private Vector3 torchlightPromptOffset = new Vector3(0f, 0.12f, 0f);
    [SerializeField] private Vector3 doorKeyPromptOffset = new Vector3(0f, 0.25f, 0f);
    [SerializeField] private Vector3 doorPromptOffset = new Vector3(0f, 0.2f, 0f);
    [SerializeField] private Vector3 testPaperPromptOffset = new Vector3(0f, 0.15f, 0f);
    [SerializeField] private Vector3 rubbishPilePromptOffset = new Vector3(0f, 0.2f, 0f);
    private MeshRenderer[] rubbishMeshes;

    private bool OfferInteraction(Vector3 worldPosition)
    {
        if (Input.GetKeyDown(KeyCode.E))
            return true;

        interactionPrompt = worldPosition;
        return false;
    }

    private void UpdateInteractionPromptView()
    {
        if (interactionPromptView == null)
            return;

        Camera view = Camera.main;
        if (!interactionPrompt.HasValue && Time.timeScale > 0f && flashlightPickup != null &&
            flashlightPickup.TryGetPickupHit(out RaycastHit flashlightHit))
        {
            Bounds bounds = flashlightHit.collider.bounds;
            interactionPrompt = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + torchlightPromptOffset;
        }

        bool visible = interactionPrompt.HasValue && view != null && Time.timeScale > 0f;
        if (visible)
        {
            Vector3 screen = view.WorldToScreenPoint(interactionPrompt.Value);
            visible = screen.z > 0f && view.pixelRect.Contains(new Vector2(screen.x, screen.y));
            if (visible)
            {
                float bob = Mathf.Sin(Time.time * 3f) * 2f;
                interactionPromptView.position = new Vector3(screen.x, screen.y + bob, 0f);
            }
        }

        if (interactionPromptView.gameObject.activeSelf != visible)
            interactionPromptView.gameObject.SetActive(visible);
    }

    void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.errorReceived -= OnVideoError;
        }
    }

    private bool PlayerInsideLivingRoom()
    {
        if (player == null)
            return false;

        // Player's transform is at their feet. Use the controller's body center.
        var controller = player.GetComponent<CharacterController>();
        Vector3 bodyCenter = controller != null
            ? player.TransformPoint(controller.center)
            : player.position + Vector3.up;
        return livingRoomArrival.Contains(bodyCenter);
    }

    private void OnDrawGizmosSelected()
    {
        Color previous = Gizmos.color;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(livingRoomArrival.center, livingRoomArrival.size);
        Gizmos.color = previous;
    }

}


