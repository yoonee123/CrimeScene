using UnityEngine;
using TMPro;
using System.Collections;

public class ItemInventoryManager : MonoBehaviour
{
    [Header("상단 안내/경고 박스 UI")]
    public GameObject noticeBoxObject;      // 안내/경고 통합 박스
    public TextMeshProUGUI noticeText;       // 박스 내부 텍스트

    [Header("ChatManager 연동")]
    public ChatManager chatManager;         // 기존 채팅 매니저

    private ItemSlot currentSelectedSlot = null;
    private Coroutine warningCoroutine;
    private bool isShowingWarning = false;

    private void Start()
    {
        if (noticeBoxObject != null) noticeBoxObject.SetActive(false);
    }

    // 아이템 슬롯 클릭 시 호출
    public void OnSelectSlot(ItemSlot clickedSlot)
    {
        // 1. 이미 선택된 아이템을 재클릭한 경우 -> 선택 해제
        if (currentSelectedSlot == clickedSlot)
        {
            DeselectCurrentItem();
            return;
        }

        // 2. 다른 아이템이 이미 선택된 상태에서 새로운 아이템 클릭 -> 중복 경고 표시
        if (currentSelectedSlot != null && currentSelectedSlot != clickedSlot)
        {
            ShowWarningNotice("아이템 중복 선택은 불가능합니다.", 5.0f);
            return;
        }

        // 3. 아이템 최초 선택
        SelectItem(clickedSlot);
    }

    private void SelectItem(ItemSlot slot)
    {
        currentSelectedSlot = slot;

        // 경고 메시지 출력 중이 아니라면 바로 텍스트 업데이트 및 표시
        if (!isShowingWarning)
        {
            UpdateNoticeText($"[{slot.itemName}](이)가 적용 되었습니다.");
        }

        // ChatManager에 첨부 아이템 정보 전달
        if (chatManager != null)
        {
            chatManager.SelectItemForAttack(slot.itemName, slot.itemId);
        }
    }

    public void DeselectCurrentItem()
    {
        if (currentSelectedSlot == null) return;

        // 경고 코루틴이 돌고 있다면 중단
        if (warningCoroutine != null) StopCoroutine(warningCoroutine);
        isShowingWarning = false;

        // 박스 숨김
        if (noticeBoxObject != null) noticeBoxObject.SetActive(false);

        // ChatManager 첨부 상태 해제
        if (chatManager != null)
        {
            chatManager.ClearSelectedItem();
        }

        currentSelectedSlot = null;
    }

    // NoticeBox의 텍스트를 5초간 경고문으로 바꾸었다가 원복하는 함수
    private void ShowWarningNotice(string warningMessage, float duration)
    {
        if (noticeBoxObject == null || noticeText == null) return;

        if (warningCoroutine != null) StopCoroutine(warningCoroutine);
        warningCoroutine = StartCoroutine(ShowWarningNoticeCoroutine(warningMessage, duration));
    }

    private IEnumerator ShowWarningNoticeCoroutine(string warningMessage, float duration)
    {
        isShowingWarning = true;
        noticeBoxObject.SetActive(true);

        // 1. 기존 선택된 아이템 문구 백업
        string originalMessage = currentSelectedSlot != null
            ? $"[{currentSelectedSlot.itemName}](이)가 적용 되었습니다."
            : "";

        // 2. 경고 텍스트 출력 (시각적 부각을 위해 색상 강조 가능)
        noticeText.text = $"<color=red>{warningMessage}</color>";

        // 3. 지정된 시간(5초) 대기
        yield return new WaitForSeconds(duration);

        // 4. 원래 안내 문구로 복구
        if (currentSelectedSlot != null)
        {
            noticeText.text = originalMessage;
        }
        else
        {
            noticeBoxObject.SetActive(false);
        }

        isShowingWarning = false;
    }

    private void UpdateNoticeText(string text)
    {
        if (noticeBoxObject != null && noticeText != null)
        {
            noticeBoxObject.SetActive(true);
            noticeText.text = text;
        }
    }
}