using System.Collections;
using UnityEngine;
using TMPro;

public class ConsoleToUI : MonoBehaviour
{
    [Header("UI Reference")]
    public TextMeshProUGUI logText; // 콘솔 멘트를 출력할 TextMeshPro

    [Header("Settings")]
    public float displayTime = 3.0f; // 멘트가 화면에 떠 있는 시간(초)

    private Coroutine clearCoroutine;

    private void OnEnable()
    {
        // 유니티 콘솔에 로그가 올라올 때마다 OnLogReceived 함수를 실행하도록 등록
        Application.logMessageReceived += OnLogReceived;
    }

    private void OnDisable()
    {
        // 스크립트가 꺼지면 이벤트 해제
        Application.logMessageReceived -= OnLogReceived;
    }

    private void OnLogReceived(string condition, string stackTrace, LogType type)
    {
        // Debug.Log로 출력된 멘트를 화면 자막에 표시
        if (logText != null)
        {
            logText.text = condition;

            // 이미 자막을 끄는 타이머가 진행 중이라면 취소하고 새로 시작
            if (clearCoroutine != null)
                StopCoroutine(clearCoroutine);

            clearCoroutine = StartCoroutine(ClearTextAfterDelay());
        }
    }

    private IEnumerator ClearTextAfterDelay()
    {
        yield return new WaitForSeconds(displayTime);
        if (logText != null)
        {
            logText.text = ""; // 일정 시간 후 자막 지우기
        }
    }
}