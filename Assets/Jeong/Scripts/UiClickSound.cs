using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 버튼 클릭 소리 (Docs/Specs/Sound_Hookup.md 4장). 메인 캔버스(심문 UI·기록 화면·안내판·쉬는 시간·엔딩·수첩)마다 하나씩 붙인다.
/// Start 에서 이 오브젝트 아래의 모든 Button(꺼진 것 포함)의 onClick 에 클릭 소리를 더한다. 버튼이 원래 하던 일은 그대로다.
/// 다시 켜질 때(OnEnable) 한 번 더 훑어, 그 사이 새로 만든 버튼(쉬는 시간 감정 목록 등)에도 붙인다. 같은 버튼에 두 번 붙이지 않는다.
/// 이 오브젝트 아래에 UiClickSound 가 또 있으면 그 아래 버튼은 가까운 쪽이 맡는다 (소리가 두 번 나지 않게).
/// clickClip 이 비어 있으면 아무 버튼에도 붙이지 않는다 (지금 동작 그대로).
/// 소리는 AudioManager 의 UI 소스(PlayUISound)로, 없으면 카메라 위치에서 낸다 (Sfx.PlayUI).
/// </summary>
public class UiClickSound : MonoBehaviour
{
    [Tooltip("버튼을 누를 때 한 번. 비우면 아무 버튼에도 붙이지 않는다. ⚠ 확인 필요 — 제안: 버튼 누르는 소리")]
    [SerializeField] private AudioClip clickClip;

    [Tooltip("소리를 붙이지 않을 버튼. 자기 소리가 따로 있는 버튼(수첩 탭 등)을 넣는다")]
    [SerializeField] private Button[] exclude;

    // 소리를 붙인 버튼. OnDestroy 에서 떼어 낸다
    private readonly List<Button> hooked = new List<Button>();
    private bool started;

    private void Start()
    {
        started = true;
        HookButtons();
    }

    private void OnEnable()
    {
        // 처음은 Start 에서. 다시 켜질 때는 그 사이 새로 생긴 버튼을 더한다
        if (started) HookButtons();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < hooked.Count; i++)
        {
            if (hooked[i] != null) hooked[i].onClick.RemoveListener(PlayClick);
        }
        hooked.Clear();
    }

    private void HookButtons()
    {
        if (clickClip == null) return;

        Button[] buttons = GetComponentsInChildren<Button>(true);
        int added = 0;
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || hooked.Contains(button) || IsExcluded(button)) continue;

            // 더 가까운 UiClickSound 가 있으면 그쪽이 맡는다
            if (button.GetComponentInParent<UiClickSound>(true) != this) continue;

            button.onClick.AddListener(PlayClick);
            hooked.Add(button);
            added++;
        }

        if (added > 0) Debug.Log($"[UiClickSound] {name}: 버튼 {added}개에 클릭 소리를 붙였습니다 (모두 {hooked.Count}개).");
    }

    private bool IsExcluded(Button button)
    {
        if (exclude == null) return false;

        for (int i = 0; i < exclude.Length; i++)
        {
            if (exclude[i] == button) return true;
        }

        return false;
    }

    private void PlayClick()
    {
        Sfx.PlayUI(clickClip);
    }
}
