using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 열려 있는 씬의 용의자 모델 5명을 머리 기준으로 찍어 Assets/Resources/SuspectPortraits/&lt;suspect_id&gt;.png 로 저장한다.
/// 명세: Docs/Specs/Suspect_Portraits_Notebook.md 3장 (UNITY-222)
///
/// 에디터 전용이다. Assets/Jeong/Editor/ 에 있으므로 플레이어 빌드에는 들어가지 않는다.
/// 씬은 저장하지 않는다 — 임시 카메라·조명은 HideFlags.HideAndDontSave 로 만들어 씬을 더럽히지 않는다.
/// (다만 꺼져 있던 용의자를 잠시 켜야 하는 경우에는 씬이 더러워질 수 있다. 그때는 저장하지 말 것. 콘솔에 경고를 남긴다)
/// </summary>
public static class SuspectPortraitCapture
{
    // 서버 GET /api/suspects 가 돌려주는 5명 (Server/data/suspects.js). 이 목록에 있는 SuspectId 만 찍는다.
    private static readonly string[] ServerSuspectIds = { "beautiful", "director", "reporter", "screening", "swan" };

    private const string OutputFolder = "Assets/Resources/SuspectPortraits";

    // ⚠ 명세 3장의 제안값. 결과를 보고 조정한다 (인스펙터가 아니라 여기 상수를 고친다)
    private const int Resolution = 512;                 // 정사각 512×512
    private const float CameraDistance = 0.6f;          // 머리 앞 0.6m
    private const float CameraFieldOfView = 30f;        // 시야각 30도
    private const float HeadHeightRatio = 0.94f;        // 머리 본이 없을 때 Renderer.bounds 에서 눈높이로 볼 비율
    private const float NearClip = 0.05f;
    private const float BackDepth = 0.8f;               // 머리 뒤 0.8m 까지만 렌더 → 뒤쪽 배경 지오메트리가 안 찍힌다
    private static readonly Color BackgroundColor = new Color32(0x1E, 0x1E, 0x1E, 0xFF); // #1E1E1E 불투명

    // 보조 조명 (명세 3-7). 기본은 "씬에 켜진 방향광이 없을 때만" 켠다
    private const float FillLightIntensity = 1.1f;
    private const float FillLightYawOffset = 25f;       // 카메라 방향에서 옆으로 살짝 틀어 입체감을 준다

    [MenuItem("CrimeScene/용의자 초상화 찍기", false, 100)]
    public static void CaptureAll()
    {
        Capture(forceFillLight: false);
    }

    [MenuItem("CrimeScene/용의자 초상화 찍기 (보조 조명 강제)", false, 101)]
    public static void CaptureAllWithFillLight()
    {
        Capture(forceFillLight: true);
    }

    private static void Capture(bool forceFillLight)
    {
        SuspectEntrance[] all = Object.FindObjectsOfType<SuspectEntrance>(true);
        List<SuspectEntrance> targets = new List<SuspectEntrance>();
        foreach (SuspectEntrance entrance in all)
        {
            if (entrance == null) continue;
            if (System.Array.IndexOf(ServerSuspectIds, entrance.SuspectId) >= 0) targets.Add(entrance);
        }

        if (targets.Count == 0)
        {
            Debug.LogWarning($"[SuspectPortraitCapture] 열려 있는 씬에서 서버 ID({string.Join(", ", ServerSuspectIds)})를 가진 SuspectEntrance 를 찾지 못했습니다. Main_Scene 을 연 뒤 다시 실행하세요.");
            return;
        }
        if (targets.Count != ServerSuspectIds.Length)
        {
            Debug.LogWarning($"[SuspectPortraitCapture] 대상이 {targets.Count}명입니다(기대 {ServerSuspectIds.Length}명). SuspectEntrance 의 suspectId 인스펙터 값을 확인하세요.");
        }

        Directory.CreateDirectory(OutputFolder);

        bool useFillLight = forceFillLight || !HasEnabledDirectionalLight();
        Debug.Log(useFillLight
            ? $"[SuspectPortraitCapture] 보조 조명을 켜고 찍습니다 (intensity {FillLightIntensity}, {(forceFillLight ? "강제" : "씬에 켜진 방향광 없음")})."
            : "[SuspectPortraitCapture] 씬 조명을 그대로 씁니다 (보조 조명 없음). 얼굴이 어두우면 메뉴의 '(보조 조명 강제)' 를 쓰세요.");

        int saved = 0;
        List<string> assetPaths = new List<string>();
        try
        {
            foreach (SuspectEntrance entrance in targets)
            {
                string assetPath = CaptureOne(entrance, useFillLight);
                if (assetPath != null)
                {
                    assetPaths.Add(assetPath);
                    saved++;
                }
            }
        }
        finally
        {
            AssetDatabase.Refresh();
        }

        foreach (string assetPath in assetPaths) ApplySpriteImportSettings(assetPath);

        Debug.Log($"[SuspectPortraitCapture] 완료: {saved}/{targets.Count}장 저장 → {OutputFolder}");
    }

    /// <summary>한 명을 찍어 PNG 로 저장하고 에셋 경로를 돌려준다. 실패하면 null</summary>
    private static string CaptureOne(SuspectEntrance entrance, bool useFillLight)
    {
        string id = entrance.SuspectId;
        GameObject subject = entrance.gameObject;

        bool wasInactive = !subject.activeSelf;
        if (wasInactive)
        {
            Debug.LogWarning($"[SuspectPortraitCapture] {id}: 꺼져 있어 잠시 켭니다. 이 때문에 씬이 '변경됨' 으로 표시될 수 있으니 저장하지 마세요.");
            subject.SetActive(true);
        }

        // 자기를 켜도 조상이 꺼져 있으면 activeInHierarchy 는 false 라 렌더러가 돌지 않는다 —
        // 카메라 배치는 정상으로 끝나서 배경만 찍힌 사진이 성공으로 기록된다 (S3 D1).
        // 조상까지 켜면 씬 오염이 커지므로 건너뛰고 경고만 낸다.
        if (!subject.activeInHierarchy)
        {
            if (wasInactive) subject.SetActive(false);
            Debug.LogWarning($"[SuspectPortraitCapture] {id}: 조상 오브젝트가 꺼져 있어 화면에 그려지지 않습니다. 배경만 찍히므로 건너뜁니다 — 부모를 켠 뒤 다시 실행하세요.");
            return null;
        }

        GameObject cameraObject = null;
        GameObject lightObject = null;
        RenderTexture renderTexture = null;
        Texture2D texture = null;
        RenderTexture previousActive = RenderTexture.active;

        try
        {
            if (!TryResolveHead(subject, out Vector3 headPosition))
            {
                Debug.LogWarning($"[SuspectPortraitCapture] {id}: 머리 위치를 찾지 못했습니다(Animator 휴머노이드 본도, Renderer 도 없음). 건너뜁니다.");
                return null;
            }

            // 평탄화를 먼저 한다 — forward 가 (거의) 수직이면 y 를 지운 뒤에야 0 벡터가 되므로,
            // 길이 검사가 평탄화보다 앞서면 0 벡터가 그대로 빠져나가 카메라가 머리와 같은 자리에 놓인다 (S3 D4).
            Vector3 facing = subject.transform.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f) facing = Vector3.forward;
            facing.Normalize();

            Vector3 cameraPosition = headPosition + facing * CameraDistance;

            cameraObject = new GameObject($"__PortraitCamera_{id}") { hideFlags = HideFlags.HideAndDontSave };
            cameraObject.transform.position = cameraPosition;
            cameraObject.transform.rotation = Quaternion.LookRotation(headPosition - cameraPosition, Vector3.up);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            camera.fieldOfView = CameraFieldOfView;
            camera.nearClipPlane = NearClip;
            camera.farClipPlane = CameraDistance + BackDepth; // 머리 뒤 배경은 잘라 낸다
            camera.orthographic = false;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.enabled = false; // 수동 Render 만 한다

            if (useFillLight)
            {
                lightObject = new GameObject($"__PortraitLight_{id}") { hideFlags = HideFlags.HideAndDontSave };
                lightObject.transform.position = cameraPosition;
                lightObject.transform.rotation = Quaternion.LookRotation(headPosition - cameraPosition, Vector3.up)
                    * Quaternion.Euler(10f, FillLightYawOffset, 0f);
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = FillLightIntensity;
                light.shadows = LightShadows.None;
            }

            renderTexture = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };
            camera.targetTexture = renderTexture;

            // 여기까지 오는 동안 무언가가 대상을 껐으면 배경만 남는다. 빈 사진을 성공으로 남기지 않는다 (S3 D1).
            if (!subject.activeInHierarchy)
            {
                Debug.LogWarning($"[SuspectPortraitCapture] {id}: 렌더 직전에 비활성 상태여서 배경만 찍힙니다. 저장하지 않고 건너뜁니다.");
                return null;
            }

            camera.Render();

            RenderTexture.active = renderTexture;
            texture = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Resolution, Resolution), 0, 0);
            texture.Apply();

            byte[] png = texture.EncodeToPNG();
            string assetPath = $"{OutputFolder}/{id}.png";
            File.WriteAllBytes(assetPath, png);
            Debug.Log($"[SuspectPortraitCapture] {id} → {assetPath} ({Resolution}×{Resolution}, {png.Length / 1024}KB)");
            return assetPath;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SuspectPortraitCapture] {id}: 촬영 실패 — {e.Message}");
            return null;
        }
        finally
        {
            RenderTexture.active = previousActive;
            if (texture != null) Object.DestroyImmediate(texture);
            if (renderTexture != null)
            {
                renderTexture.Release();
                Object.DestroyImmediate(renderTexture);
            }
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
            if (lightObject != null) Object.DestroyImmediate(lightObject);
            if (wasInactive) subject.SetActive(false);
        }
    }

    /// <summary>머리 위치: 휴머노이드 Head 본 → 없으면 Renderer 합친 bounds 상단 부근</summary>
    private static bool TryResolveHead(GameObject subject, out Vector3 headPosition)
    {
        Animator animator = subject.GetComponent<Animator>();
        if (animator == null) animator = subject.GetComponentInChildren<Animator>(true);
        if (animator != null && animator.isHuman)
        {
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
            {
                headPosition = head.position;
                return true;
            }
        }

        Renderer[] renderers = subject.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            headPosition = Vector3.zero;
            return false;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        headPosition = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * HeadHeightRatio, bounds.center.z);
        return true;
    }

    private static bool HasEnabledDirectionalLight()
    {
        foreach (Light light in Object.FindObjectsOfType<Light>(true))
        {
            if (light != null && light.isActiveAndEnabled && light.type == LightType.Directional && light.intensity > 0f) return true;
        }
        return false;
    }

    /// <summary>Sprite(2D and UI) 로 임포트해야 Resources.Load&lt;Sprite&gt; 가 값을 돌려준다</summary>
    private static void ApplySpriteImportSettings(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[SuspectPortraitCapture] {assetPath}: TextureImporter 를 얻지 못해 Sprite 설정을 건너뜁니다.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
    }
}
