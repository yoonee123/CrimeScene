using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 심박수 판의 심전도 선 (Docs/Specs/Bpm_Ecg_Ui.md 4-1).
/// 오른쪽에서 새 샘플이 들어와 왼쪽으로 흐르고, Beat() 를 부를 때마다 P-QRS-T 파형 하나를 그린다.
/// 선 색은 Graphic.color 를 그대로 쓰고, 뒤에 세로 격자선을 함께 그린다.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class EcgGraph : MaskableGraphic
{
    [Header("흐름")]
    [Tooltip("화면에 보이는 샘플 수. 보이는 시간(초) = sampleCount / scrollSpeed")]
    [Range(20, 1000)]
    public int sampleCount = 200;
    [Tooltip("초당 밀어 넣는 샘플 수. 프레임률과 무관하게 시간 기준으로 흐른다")]
    [Range(10f, 500f)]
    public float scrollSpeed = 100f;

    [Header("선")]
    [Range(0.5f, 10f)]
    public float lineWidth = 2f;
    [Tooltip("R 파 꼭대기 높이 (RectTransform 높이 비율)")]
    [Range(0.1f, 1f)]
    public float amplitude = 0.6f;
    [Tooltip("평평한 선의 높이 (RectTransform 높이 비율, 아래에서부터)")]
    [Range(0f, 1f)]
    public float baseline = 0.35f;

    [Header("격자")]
    [Tooltip("세로 격자선 색. 알파 0 이면 그리지 않는다")]
    public Color gridColor = new Color(0x4F / 255f, 0xB3 / 255f, 0xD9 / 255f, 0.15f);
    [Range(0, 40)]
    public int gridColumns = 8;
    [Range(0.5f, 5f)]
    public float gridLineWidth = 1f;

    // 파형 하나의 길이(초). 가장 짧은 박동 간격(0.4초) 안에 끝나야 겹치지 않는다
    private const float WaveDuration = 0.36f;

    private float[] samples;
    private int head;            // 가장 오래된 샘플 위치 (= 다음에 덮어쓸 위치)
    private float accumulator;   // 아직 밀어 넣지 않은 샘플 몫
    private bool waveActive;
    private float waveTime;      // 지금 그리는 파형의 경과 시간(초)

    /// <summary>
    /// 다음 샘플부터 파형 하나를 그리기 시작한다. 그리던 파형이 있으면 처음부터 다시 그린다
    /// </summary>
    public void Beat()
    {
        waveActive = true;
        waveTime = 0f;
    }

    /// <summary>
    /// 선을 평평하게 되돌린다
    /// </summary>
    public void Clear()
    {
        EnsureBuffer();
        System.Array.Clear(samples, 0, samples.Length);
        head = 0;
        accumulator = 0f;
        waveActive = false;
        waveTime = 0f;
        SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        // 숨겨졌다 다시 켜지면 평평한 선에서 시작한다
        Clear();
    }

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        raycastTarget = false;
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        if (samples != null && samples.Length != Mathf.Max(2, sampleCount)) Clear();
    }
#endif

    private void Update()
    {
        if (!Application.isPlaying) return;
        EnsureBuffer();

        accumulator += Time.deltaTime * scrollSpeed;
        int count = Mathf.FloorToInt(accumulator);
        if (count <= 0) return;
        accumulator -= count;

        // 긴 멈춤 뒤에도 한 화면 분량 이상은 밀지 않는다
        int skip = Mathf.Max(0, count - samples.Length);
        float step = 1f / scrollSpeed;
        if (skip > 0) AdvanceWave(step * skip);

        for (int i = skip; i < count; i++)
        {
            samples[head] = waveActive ? Wave(waveTime) : 0f;
            head = (head + 1) % samples.Length;
            AdvanceWave(step);
        }

        SetVerticesDirty();
    }

    private void AdvanceWave(float dt)
    {
        if (!waveActive) return;
        waveTime += dt;
        if (waveTime >= WaveDuration) waveActive = false;
    }

    // 작은 P 파 → 짧은 하강(Q) → 높은 R 파 → 짧은 하강(S) → 완만한 T 파. R 꼭대기가 1
    private static float Wave(float t)
    {
        return Bump(t, 0.05f, 0.018f, 0.15f)
             + Bump(t, 0.115f, 0.008f, -0.12f)
             + Bump(t, 0.14f, 0.014f, 1f)
             + Bump(t, 0.17f, 0.01f, -0.25f)
             + Bump(t, 0.27f, 0.035f, 0.3f);
    }

    private static float Bump(float t, float center, float width, float height)
    {
        float x = (t - center) / width;
        return height * Mathf.Exp(-0.5f * x * x);
    }

    private void EnsureBuffer()
    {
        int n = Mathf.Max(2, sampleCount);
        if (samples != null && samples.Length == n) return;
        samples = new float[n];
        head = 0;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        EnsureBuffer();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f) return;

        if (gridColor.a > 0f && gridColumns > 0)
        {
            for (int c = 1; c < gridColumns; c++)
            {
                float x = r.xMin + r.width * c / gridColumns;
                AddQuad(vh, new Vector2(x, r.yMin), new Vector2(x, r.yMax), gridLineWidth, gridColor, false);
            }
        }

        int n = samples.Length;
        float baseY = r.yMin + r.height * baseline;
        float scaleY = r.height * amplitude;
        Vector2 prev = Vector2.zero;

        for (int i = 0; i < n; i++)
        {
            float v = samples[(head + i) % n];
            Vector2 p = new Vector2(r.xMin + r.width * i / (n - 1), baseY + v * scaleY);
            if (i > 0) AddQuad(vh, prev, p, lineWidth, color, true);
            prev = p;
        }
    }

    // a→b 선분을 두께 width 의 사각형으로 그린다. overlap 이면 양 끝을 반 두께만큼 늘려 꺾이는 곳의 틈을 메운다
    private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 c, bool overlap)
    {
        Vector2 dir = b - a;
        if (dir.sqrMagnitude < 1e-6f) return;
        dir.Normalize();
        Vector2 n = new Vector2(-dir.y, dir.x) * (width * 0.5f);
        if (overlap)
        {
            a -= dir * (width * 0.5f);
            b += dir * (width * 0.5f);
        }

        int start = vh.currentVertCount;
        vh.AddVert(a - n, c, Vector2.zero);
        vh.AddVert(a + n, c, Vector2.zero);
        vh.AddVert(b + n, c, Vector2.zero);
        vh.AddVert(b - n, c, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
