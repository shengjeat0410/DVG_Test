
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(BoxCollider2D))]
public class CatWindowSwitcher : MonoBehaviour
{
    [Header("Cats")]
    public CatShadowMovement currentCat;
    public CatShadowMovement nextCat;

    [Header("Transition Points")]
    public Transform exitPoint;
    public Transform entryStart;
    public Transform entryPoint;

    [Header("Transition Platforms")]
    public ShadowProjection exitPlatform;
    public ShadowProjection entryPlatform;

    [Header("Shadow Displays")]
    public GameObject currentShadowDisplay;
    public GameObject nextShadowDisplay;

    [Header("Settings")]
    public float walkingSpeed = 0.5f;
    public float switchDelay = 0.1f;

    [Header("Diagnostic Settings")]
    public bool skipEntryWalk = false;
    public bool freezeNextCat = false;

    [Header("Runtime Debug")]
    [SerializeField] private bool transitioning;
    [SerializeField] private bool completed;
    [SerializeField] private bool aimingAtCurrentWindow;
    [SerializeField] private bool insideTrigger;

    [SerializeField] private string transitionState;

    private BoxCollider2D triggerBox;

    void Awake()
    {
        triggerBox = GetComponent<BoxCollider2D>();
    }

    void Update()
    {
        if (transitioning || completed)
            return;

        if (currentCat == null ||
            nextCat == null ||
            exitPoint == null ||
            entryStart == null ||
            entryPoint == null ||
            entryPlatform == null)
        {
            return;
        }

        if (!currentCat.isActiveAndEnabled)
            return;

        aimingAtCurrentWindow =
            currentCat.GetFlashlightTarget(out _);

        Vector3 localPosition =
            transform.InverseTransformPoint(
                currentCat.transform.position
            );

        Vector2 difference =
            (Vector2)localPosition - triggerBox.offset;

        insideTrigger =
            Mathf.Abs(difference.x) <=
                triggerBox.size.x * 0.5f &&
            Mathf.Abs(difference.y) <=
                triggerBox.size.y * 0.5f;

        if (!aimingAtCurrentWindow)
            return;

        if (currentCat.IsJumping ||
            currentCat.IsTransitioning)
        {
            return;
        }

        if (currentCat.catAnimation != null &&
            currentCat.catAnimation.BlockMovement)
        {
            return;
        }

        if (insideTrigger)
        {
            StartCoroutine(SwitchWindow());
        }
    }

    IEnumerator SwitchWindow()
    {
        transitioning = true;

        transitionState = "Walking To Exit";

        // Walk along the exit shadow platform.
        currentCat.WalkToTransitionPoint(
            exitPoint,
            walkingSpeed,
            exitPlatform
        );

        yield return new WaitUntil(
            () => !currentCat.IsTransitioning
        );

        if (!currentCat.TransitionSucceeded)
        {
            transitioning = false;
            transitionState = "Exit Failed";
            yield break;
        }

        currentCat.gameObject.SetActive(false);

        if (currentShadowDisplay != null)
        {
            currentShadowDisplay.SetActive(false);
        }

        yield return new WaitForSeconds(switchDelay);

        transitionState = "Preparing Entry";

        nextCat.enabled = false;

        Rigidbody2D nextRB =
            nextCat.GetComponent<Rigidbody2D>();

        if (nextRB != null)
        {
            nextRB.simulated = false;
        }

        Transform spawnMarker = skipEntryWalk
            ? entryPoint
            : entryStart;

        nextCat.transform.position =
            spawnMarker.position;

        nextCat.gameObject.SetActive(true);

        // Keep the cat shadow hidden until
        // it has a valid supporting platform.
        if (nextShadowDisplay != null)
        {
            nextShadowDisplay.SetActive(false);
        }

        yield return null;

        transitionState = "Waiting For Entry Platform";

        // Wait until the projected entry platform
        // exists and the cat can attach to it.
        while (!nextCat.AttachToTransitionPlatform(
            entryPlatform,
            spawnMarker))
        {
            yield return null;
        }

        if (nextShadowDisplay != null)
        {
            nextShadowDisplay.SetActive(true);
        }

        if (!skipEntryWalk)
        {
            transitionState = "Walking On Entry Platform";

            nextCat.enabled = true;

            nextCat.WalkToTransitionPoint(
                entryPoint,
                walkingSpeed,
                entryPlatform
            );

            yield return new WaitUntil(
                () => !nextCat.IsTransitioning
            );
        }

        nextCat.WaitForWindowAim();
        nextCat.enabled = !freezeNextCat;

        transitioning = false;
        completed = true;

        transitionState = "Completed";

        Debug.Log("Cat window transition completed.");
    }
}
