using UnityEngine;
using TMPro;

public class Stopwatch : MonoBehaviour
{
    [Header("타이머 설정")]
    public float countdownTime = 180f;
    public bool isFinished = false;

    [Header("UI 연결 (자동 찾기)")]
    public TextMeshProUGUI timerText;

    void Awake()
    {
        // UI가 연결 안 되어 있으면 알아서 찾아라
        if (timerText == null) timerText = GetComponentInChildren<TextMeshProUGUI>();
    }

    void Update()
    {
        if (isFinished) return;
        countdownTime -= Time.deltaTime;

        if (countdownTime <= 0)
        {
            countdownTime = 0;
            isFinished = true;
        }

        if (timerText != null)
        {
            timerText.color = (countdownTime <= 30.0f) ? Color.red : Color.white;
            UpdateTimerDisplay();
        }
    }

    void UpdateTimerDisplay()
    {
        int minutes = Mathf.FloorToInt(countdownTime / 60f);
        int seconds = Mathf.FloorToInt(countdownTime % 60f);
        int milliseconds = Mathf.FloorToInt((countdownTime * 100f) % 100f);
        timerText.text = string.Format("00:{0:D2}:{1:D2}:{2:D2}", minutes, seconds, milliseconds);
    }
}