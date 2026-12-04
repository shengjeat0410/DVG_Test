using System.Collections;
using UnityEngine;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    public TMP_Text promptText;
    public GameObject tickIcon;            // tick image next to the text, starts disabled
    public FlashlightToggle flashlight;
    public ObjectPickup objectPickup;
    public float moveTimeNeeded = 1f;      // seconds of walking to complete step 1
    public float tickShowTime = 1f;

    int step = 0;
    float movedTime;
    bool changing;

    void Start() { ShowStep(0); }

    void Update()
    {
        if (changing) return;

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
        else if (step == 2 && Input.GetKeyDown(KeyCode.L))
        {
            StartCoroutine(Complete());
        }
        else if (step == 3 && objectPickup.IsHolding) StartCoroutine(Complete());
        else if (step == 4 && objectPickup.IsHolding &&
        (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
        Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)))
        {
            StartCoroutine(Complete());
        }
    }

    IEnumerator Complete()
    {
        changing = true;
        tickIcon.SetActive(true);
        yield return new WaitForSeconds(tickShowTime);
        tickIcon.SetActive(false);
        step++;
        ShowStep(step);
        changing = false;
    }

    void ShowStep(int s)
    {
        switch (s)
        {
            case 0: promptText.text = "Use WASD to move"; break;
            case 1: promptText.text = "Press E to pick up the torch"; break;
            case 2: promptText.text = "Press L to toggle the light"; break;
            case 3: promptText.text = "Press E to pick up the item"; break;
            case 4: promptText.text = "Hold the item and use the arrow keys to rotate it"; break;
            default: promptText.text = ""; break;   // add more steps here
        }
    }
}