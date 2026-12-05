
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
    [SerializeField] private Vector3 actualPosition;
    [SerializeField] private Vector3 expectedPosition;
    [SerializeField] private float distanceFromEntry;

    private BoxCollider2D triggerBox;

    void Awake()
    {
        triggerBox = GetComponent<BoxCollider2D>();
    }

    void Update()
    {
        if (nextCat != null && entryPoint != null)
        {
            actualPosition = nextCat.transform.position;
            expectedPosition = entryPoint.position;

            distanceFromEntry = Vector3.Distance(
                actualPosition,
                expectedPosition
            );
        }

        if (transitioning || completed)
            return;

        if (currentCat == null || nextCat == null ||
            exitPoint == null || entryStart == null ||
            entryPoint == null)
            return;

        if (!currentCat.isActiveAndEnabled)
            return;

        // Check whether the flashlight is aimed
        // inside the current window.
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

        // Do not transition when aiming outside
        // the current window.
        if (!aimingAtCurrentWindow)
            return;

        if (currentCat.IsJumping ||
            currentCat.IsTransitioning)
            return;

        if (currentCat.catAnimation != null &&
            currentCat.catAnimation.BlockMovement)
            return;

        if (insideTrigger)
        {
            StartCoroutine(SwitchWindow());
        }
    }

    IEnumerator SwitchWindow()
    {
        transitioning = true;

        // Walk out of the wide window.
        currentCat.WalkToTransitionPoint(
            exitPoint, walkingSpeed
        );

        yield return new WaitUntil(
            () => !currentCat.IsTransitioning
        );

        currentCat.gameObject.SetActive(false);

        if (currentShadowDisplay != null)
            currentShadowDisplay.SetActive(false);

        yield return new WaitForSeconds(switchDelay);

        // Prepare the second cat.
        nextCat.enabled = false;

        Rigidbody2D nextRB =
            nextCat.GetComponent<Rigidbody2D>();

        if (nextRB != null)
            nextRB.simulated = false;

        Vector3 spawnPosition = skipEntryWalk
            ? entryPoint.position
            : entryStart.position;

        nextCat.transform.position = spawnPosition;
        nextCat.gameObject.SetActive(true);

        if (nextShadowDisplay != null)
            nextShadowDisplay.SetActive(true);

        yield return null;

        nextCat.transform.position = spawnPosition;

        if (!skipEntryWalk)
        {
            nextCat.enabled = true;

            nextCat.WalkToTransitionPoint(
                entryPoint, walkingSpeed
            );

            yield return new WaitUntil(
                () => !nextCat.IsTransitioning
            );
        }
        nextCat.WaitForWindowAim();
        nextCat.enabled = !freezeNextCat;

        transitioning = false;
        completed = true;

        Debug.Log(
            "Cat window transition completed." +
            "\nActual: " + nextCat.transform.position +
            "\nExpected: " + entryPoint.position +
            "\nDistance: " + Vector3.Distance(
                nextCat.transform.position,
                entryPoint.position
            )
        );
    }
}
