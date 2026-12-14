using TMPro;
using UnityEngine;

public class RunTimerUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private GearPullManager gearPullManager;

    [Header("Timer Settings")]
    [SerializeField] private bool pauseDuringGearPull = true;
    private float elapsedSeconds;
    private bool stopped;
    [SerializeField] private float startDelay = 9f;
    private float delayRemaining;
    public float ElapsedSeconds => elapsedSeconds;

    private void Start()
    {
        delayRemaining = startDelay;

        if (waveManager == null)
            waveManager = WaveManager.Instance;

        if (waveManager != null && gearPullManager == null)
            gearPullManager = waveManager.gearPullManager;

        if (waveManager == null)
        {
            Debug.LogError(
                "[RunTimerUI] No WaveManager found. Assign it in the Inspector.",
                this
            );
        }

        if (timerText == null)
        {
            Debug.LogError(
                "[RunTimerUI] No TMP Timer Text assigned.",
                this
            );
        }

        RefreshText();
    }

    private void Update()
    {
        if (stopped)
            return;

        if (waveManager != null && waveManager.IsGameOver)
        {
            stopped = true;
            RefreshText();
            return;
        }

        if (pauseDuringGearPull &&
            gearPullManager != null &&
            gearPullManager.IsOpen)
        {
            return;
        }

        if (delayRemaining > 0f)
        {
            delayRemaining -= Time.deltaTime;
            return;
        }

        elapsedSeconds += Time.deltaTime;

        RefreshText();
    }

    private void RefreshText()
    {
        if (timerText == null)
            return;

        int totalSeconds = Mathf.FloorToInt(elapsedSeconds);

        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds / 60) % 60;
        int seconds = totalSeconds % 60;

        timerText.text = hours > 0
            ? $"TIME: {hours:00}:{minutes:00}:{seconds:00}"
            : $"TIME: {totalSeconds / 60:00}:{seconds:00}";
    }
}