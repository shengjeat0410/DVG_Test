
using UnityEngine;
using TMPro;
using UnityEngine.Events;

public class TimerSystem : MonoBehaviour
{
    [Header("References")]
    public TMP_Text timerText;

    [Header("Timer Settings")]
    public float duration = 300f;
    public float warningTime = 30f;

    [Header("Timer Colors")]
    public Color normalColor = Color.white;
    public Color warningColor = Color.red;

    [Header("Events")]
    public UnityEvent onTimeUp;

    [Header("Runtime Debug")]
    [SerializeField] private float remainingTime;
    [SerializeField] private bool isRunning;

    public float RemainingTime => remainingTime;

    void Start()
    {
        ResetTimer();
    }

    void Update()
    {
        if (!isRunning)
            return;

        remainingTime -= Time.deltaTime;
        remainingTime = Mathf.Max(remainingTime, 0f);

        UpdateTimerDisplay();

        if (remainingTime <= 0f)
        {
            isRunning = false;
            Debug.Log("Time's Up!");

            onTimeUp?.Invoke();
        }
    }

    void UpdateTimerDisplay()
    {
        if (timerText == null)
            return;

        int totalSeconds = Mathf.CeilToInt(remainingTime);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        timerText.text = $"{minutes:00}:{seconds:00}";

        timerText.color = remainingTime <= warningTime
            ? warningColor
            : normalColor;
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void ResetTimer()
    {
        remainingTime = Mathf.Max(0f, duration);
        isRunning = true;
        UpdateTimerDisplay();
    }
}
