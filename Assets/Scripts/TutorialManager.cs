using System.Collections;
using UnityEngine;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text promptText;
    public TMP_Text subtitleText; // Boy's internal monologue
    public GameObject tickIcon;
    public GameObject tutorialCanvas;

    [Header("Gameplay References")]
    public FlashlightToggle flashlight;
    public ObjectPickup objectPickup;
    public CatShadowMovement catShadow;
    public CatShadowAnimation catAnimation;
    public ShadowProjection thirdWindowShadow;

    [Header("Settings")]
    public float moveTimeNeeded = 1f;
    public float tickShowTime = 1f;

    int step = 0;
    float movedTime;
    bool changing;
    bool catWasMoving;
    bool jumpCompleted;
    bool reachedThirdWindow;
    bool catCallStarted;
    bool wasWaitingForMeow;

    void Start() { ShowStep(0); }

    void Update()
    {
        if (changing) return;

        Light flashlightLight = flashlight ? flashlight.GetComponent<Light>() : null;
        bool lightOn = flashlightLight != null && flashlightLight.enabled;
        float catSpeed = catShadow ? catShadow.CurrentMoveSpeed : 0f;
        bool catJumping = catShadow ? catShadow.IsJumping : false;
        bool catInLight = IsCatInLight();

        // Check if cat reached third window
        if (catShadow != null && thirdWindowShadow != null)
        {
            if (catShadow.SupportingShadow == thirdWindowShadow)
                reachedThirdWindow = true;
        }

        if (step == 0)
        {
            bool moving = Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0;
            if (moving) movedTime += Time.deltaTime;
            if (movedTime >= moveTimeNeeded) StartCoroutine(Complete());
        }
        else if (step == 1 && flashlight.HasFlashlight)
        {
            StartCoroutine(Complete());
        }
        else if (step == 2)
        {
            if (lightOn && catSpeed > 0.2f)
                StartCoroutine(Complete());
        }
        else if (step == 3)
        {
            if (catJumping)
                jumpCompleted = true;
            if (jumpCompleted && catSpeed > 0.2f)
                StartCoroutine(Complete());
        }
        else if (step == 4)
        {
            // Only show this step after cat reaches third window
            if (!reachedThirdWindow) return;

            // Track cat call response using CatShadowAnimation's calling state
            bool isCalling = catAnimation ? catAnimation.IsCallingCat : false;
            bool waitingForMeow = catAnimation ? catAnimation.IsWaitingForMeow : false;

            // Detect start of call (IsCallingCat becomes true)
            if (!catCallStarted && isCalling)
                catCallStarted = true;

            // Complete when meow finishes (waitingForMeow: true -> false)
            if (catCallStarted && !waitingForMeow && wasWaitingForMeow)
            {
                catCallStarted = false;
                StartCoroutine(Complete());
            }
            wasWaitingForMeow = waitingForMeow;
        }
    }

    bool IsCatInLight()
    {
        if (catShadow == null || flashlight == null) return false;
        var light = flashlight.GetComponent<Light>();
        if (light == null || !light.enabled) return false;

        Vector3 catPos = catShadow.transform.position;
        Vector3 dir = catPos - light.transform.position;
        if (dir.magnitude > light.range) return false;
        float angle = Vector3.Angle(light.transform.forward, dir);
        return angle <= light.spotAngle * 0.5f;
    }

    IEnumerator Complete()
    {
        changing = true;
        tickIcon.SetActive(true);
        yield return new WaitForSeconds(tickShowTime);
        tickIcon.SetActive(false);
        step++;
        movedTime = 0f;
        catWasMoving = false;
        jumpCompleted = false;
        reachedThirdWindow = false;
        catCallStarted = false;
        wasWaitingForMeow = false;

        if (step >= 5) // Tutorial complete after step 4
        {
            // Hide entire tutorial UI
            if (tutorialCanvas != null) tutorialCanvas.SetActive(false);
            gameObject.SetActive(false); // Disable TutorialManager
        }
        else
        {
            ShowStep(step);
        }
        changing = false;
    }

    void ShowStep(int s)
    {
        switch (s)
        {
            case 0:
                promptText.text = "WASD to move";
                SetSubtitle(""); // No subtitle for step 0
                break;
            case 1:
                promptText.text = "Press E to pick up torch";
                SetSubtitle("I should grab that torch...");
                break;
            case 2:
                promptText.text = "Press L to light it, aim at cat";
                SetSubtitle("I can light the way for the cat.");
                break;
            case 3:
                promptText.text = "Move light to connect shadows";
                SetSubtitle("Maybe I can bridge the shadows...");
                break;
            case 4:
                promptText.text = "Cat lost? Press Space to call";
                SetSubtitle("I should call it back.");
                break;
            default:
                promptText.text = "";
                SetSubtitle("");
                break;
        }
    }

    void SetSubtitle(string text)
    {
        if (subtitleText != null)
        {
            subtitleText.text = text;
        }
    }
}