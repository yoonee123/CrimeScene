using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 전체 볼륨 슬라이더 묶음 (Docs/Specs/Login_Volume.md 4장). 로그인 화면·쉬는 시간 화면에 하나씩 둔다.
/// 값은 VolumeSettings 에만 있다 — 다른 VolumeSlider 가 바꾸면 Changed 로 받아 자기 슬라이더를 맞춘다.
/// 이 컴포넌트는 소리 버튼처럼 늘 켜진 오브젝트에 붙이고 popup 은 그 자식으로 둔다 — popup 에 붙이면 닫힌 동안 버튼이 동작하지 않는다.
/// 버튼·슬라이더 이벤트는 이 스크립트가 Awake 에서 붙인다 (인스펙터 OnClick·OnValueChanged 에 따로 넣지 않는다).
/// 키보드 포커스·UIFocus 는 건드리지 않는다.
/// </summary>
public class VolumeSlider : MonoBehaviour
{
    [Header("슬라이더")]
    [Tooltip("0~1. 켜질 때 현재 볼륨으로 맞추고, 바꾸면 VolumeSettings.Set")]
    [SerializeField] private Slider slider;
    [Tooltip("'70%' 처럼 (선택)")]
    [SerializeField] private TMP_Text percentLabel;

    [Header("소리 버튼 + 판 (선택)")]
    [Tooltip("누르면 popup 을 켜고 끈다 (시안의 스피커 버튼)")]
    [SerializeField] private Button toggleButton;
    [Tooltip("슬라이더가 든 작은 판. 처음엔 꺼 둔다. 판 배경 Image 의 Raycast Target 을 켜 둔다 — 꺼져 있으면 판 빈 곳을 눌러도 '밖' 으로 본다")]
    [SerializeField] private GameObject popup;
    [Tooltip("⚠ 확인 필요(제안 켬): 판 밖을 누르면 닫힌다")]
    [SerializeField] private bool closeOnOutsideClick = true;

    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private PointerEventData pointerData;
    private EventSystem pointerDataOwner;

    /// <summary>판이 열려 있는지 (popup 이 없으면 false)</summary>
    public bool IsPopupOpen => popup != null && popup.activeSelf;

    private void Awake()
    {
        if (popup != null && popup == gameObject)
        {
            Debug.LogWarning("[VolumeSlider] popup 이 이 컴포넌트와 같은 오브젝트입니다. 닫힌 동안 소리 버튼이 동작하지 않으니 컴포넌트를 늘 켜진 부모로 옮기세요.", this);
        }

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(OnSliderChanged);
        }
        else
        {
            Debug.LogWarning("[VolumeSlider] slider 가 연결되지 않아 볼륨을 바꿀 수 없습니다.", this);
        }

        if (toggleButton != null) toggleButton.onClick.AddListener(TogglePopup);
        if (popup != null) popup.SetActive(false);
    }

    private void OnEnable()
    {
        VolumeSettings.Changed += HandleVolumeChanged;
        Sync(VolumeSettings.Volume);
    }

    private void OnDisable()
    {
        VolumeSettings.Changed -= HandleVolumeChanged;

        // 쉬는 시간 화면이 닫히는 등으로 꺼지면 판도 닫는다 — 다시 켜질 때 처음처럼 닫힌 채로 시작한다
        if (popup != null && popup != gameObject) popup.SetActive(false);
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnSliderChanged);
        if (toggleButton != null) toggleButton.onClick.RemoveListener(TogglePopup);
    }

    private void Update()
    {
        if (!closeOnOutsideClick || !IsPopupOpen) return;
        if (!Input.GetMouseButtonDown(0)) return;

        if (!IsPointerOverPopupOrButton()) popup.SetActive(false);
    }

    // ---------------------------------------------------------------
    // 값
    // ---------------------------------------------------------------

    private void OnSliderChanged(float value)
    {
        VolumeSettings.Set(value);
        Sync(VolumeSettings.Volume);   // 같은 값이라 Changed 가 오지 않아도 글자를 맞춘다
    }

    private void HandleVolumeChanged(float value)
    {
        Sync(value);
    }

    // 되먹임 없이 슬라이더·글자를 맞춘다 (SetValueWithoutNotify 는 onValueChanged 를 부르지 않는다)
    private void Sync(float value)
    {
        if (slider != null) slider.SetValueWithoutNotify(value);
        if (percentLabel != null) percentLabel.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    // ---------------------------------------------------------------
    // 판 열고 닫기
    // ---------------------------------------------------------------

    private void TogglePopup()
    {
        if (popup == null) return;
        popup.SetActive(!popup.activeSelf);
    }

    // 누른 자리의 UI 가 판이나 소리 버튼 안인지. 소리 버튼을 '밖' 으로 보면 여기서 닫고 버튼이 다시 여는 일이 생긴다.
    // EventSystem 이 없으면 UI 를 누를 수 없으므로 닫지 않는다
    private bool IsPointerOverPopupOrButton()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return true;

        if (pointerData == null || pointerDataOwner != eventSystem)
        {
            pointerData = new PointerEventData(eventSystem);
            pointerDataOwner = eventSystem;
        }
        pointerData.position = Input.mousePosition;

        raycastResults.Clear();
        eventSystem.RaycastAll(pointerData, raycastResults);

        Transform popupRoot = popup.transform;
        Transform buttonRoot = toggleButton != null ? toggleButton.transform : null;
        foreach (RaycastResult result in raycastResults)
        {
            if (result.gameObject == null) continue;
            Transform hit = result.gameObject.transform;
            if (hit.IsChildOf(popupRoot)) return true;
            if (buttonRoot != null && hit.IsChildOf(buttonRoot)) return true;
        }
        return false;
    }
}
