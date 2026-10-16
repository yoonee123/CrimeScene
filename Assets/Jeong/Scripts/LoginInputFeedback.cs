using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로그인 씬의 입력 보조. 로그인 씬의 늘 켜진 오브젝트(예: Canvas)에 하나만 붙인다.
/// 커서: 켜질 때와 첫 프레임에 커서 잠금을 풀고 보이게 한다 — 에디터에서 메인 씬 Play 의 잠금(PlayerController)이 이어져도 Esc 없이 입력칸을 누를 수 있게.
/// 누름 표시: 포커스된 입력칸의 배경 Image(targetGraphic)를 focusColor 로 칠하고, 포커스가 빠지면 Awake 에 기억한 원래 색으로 되돌린다.
/// 색은 포커스 칸(또는 focusColor)이 바뀐 프레임에만 쓴다. focusColor 알파가 0 이면 표시를 끈다(원래 색 그대로).
/// 캐럿 설정은 건드리지 않는다.
/// 명세: Docs/Specs/Login_Input_Feedback.md 2장
/// </summary>
public class LoginInputFeedback : MonoBehaviour
{
    [Header("입력칸")]
    [Tooltip("누름 표시를 할 입력칸. 비우면 같은 씬의 TMP_InputField 를 모두 (꺼진 것 포함 — 회원가입·계정 찾기 칸까지)")]
    [SerializeField] private TMP_InputField[] fields;

    [Header("누름 표시")]
    [Tooltip("⚠ 확인 필요(제안 #E8DCC6 알파 0.12): 포커스된 칸의 배경 색. 알파 0 이면 표시 끔")]
    [SerializeField] private Color focusColor = new Color(0.9098039f, 0.8627451f, 0.7764706f, 0.12f);

    // fields 와 같은 순서의 배경 Image 와 그 원래 색 (Image 가 없는 칸은 null — 건너뛴다)
    private Image[] backgrounds;
    private Color[] originalColors;

    // 지금 칠해 둔 칸의 번호 (-1 = 없음) 과 그때 쓴 색
    private int paintedIndex = -1;
    private Color paintedColor;

    private void Awake()
    {
        if (fields == null || fields.Length == 0) fields = FindFieldsInScene();

        backgrounds = new Image[fields.Length];
        originalColors = new Color[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            Image background = FindBackground(fields[i]);
            if (background == null) continue;

            backgrounds[i] = background;
            originalColors[i] = background.color;
        }

        if (fields.Length == 0)
        {
            Debug.LogWarning("[LoginInputFeedback] 입력칸을 찾지 못해 누름 표시를 하지 않습니다.", this);
        }
    }

    private void OnEnable()
    {
        UnlockCursor();
    }

    // 다른 스크립트가 Awake·OnEnable 에서 잠가도 첫 프레임에 다시 푼다
    private void Start()
    {
        UnlockCursor();
    }

    // 꺼질 때 칠한 칸을 원래 색으로 — 다시 켜지면 Update 가 지금 포커스 칸을 다시 칠한다
    private void OnDisable()
    {
        RestorePainted();
    }

    private void Update()
    {
        int focused = FindFocusedIndex();
        if (focused == paintedIndex && (focused < 0 || paintedColor == focusColor)) return;

        if (focused != paintedIndex) RestorePainted();
        if (focused < 0) return;

        // 알파 0 은 표시 끔 — 원래 색을 그대로 둔다
        backgrounds[focused].color = focusColor.a > 0f ? focusColor : originalColors[focused];
        paintedIndex = focused;
        paintedColor = focusColor;
    }

    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // 포커스된 칸 중 배경 Image 가 있는 첫 칸 (없으면 -1)
    private int FindFocusedIndex()
    {
        for (int i = 0; i < fields.Length; i++)
        {
            if (backgrounds[i] != null && fields[i] != null && fields[i].isFocused) return i;
        }
        return -1;
    }

    private void RestorePainted()
    {
        if (paintedIndex >= 0 && backgrounds != null && backgrounds[paintedIndex] != null)
        {
            backgrounds[paintedIndex].color = originalColors[paintedIndex];
        }
        paintedIndex = -1;
    }

    // 같은 씬의 TMP_InputField 전부 (꺼진 오브젝트 아래 것도).
    // 씬을 읽는 중인 Awake 에서는 scene.GetRootGameObjects 가 "not loaded" 로 실패할 수 있어 전체를 찾고 씬으로 거른다
    private TMP_InputField[] FindFieldsInScene()
    {
        var found = new List<TMP_InputField>();
        foreach (TMP_InputField field in FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (field.gameObject.scene == gameObject.scene) found.Add(field);
        }
        return found.ToArray();
    }

    // 배경은 입력칸의 targetGraphic. 그게 Image 가 아니면 입력칸 오브젝트의 Image
    private static Image FindBackground(TMP_InputField field)
    {
        if (field == null) return null;
        if (field.targetGraphic is Image image) return image;
        return field.GetComponent<Image>();
    }
}
