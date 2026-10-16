using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 프로젝트 정리 조사 도구 (Docs/Specs/Project_Audit.md, UNITY-256).
/// 안 쓰는 스크립트·씬, 메인 씬의 안 쓰는 오브젝트, 정적 성능 지표를 모아 Markdown 한 장(ProjectAudit.md)으로 쓴다.
///
/// 조사만 한다 — 아무것도 지우거나 고치거나 저장하지 않는다.
/// 씬·프리팹 내용은 텍스트가 아니라 AssetDatabase·EditorSceneManager·SerializedObject 로 판단한다
/// (프리팹 인스턴스 속 컴포넌트는 씬 파일 텍스트에 보이지 않는다 — 규약 5장).
/// 메인 씬은 추가(Additive)로 열어 읽고 저장하지 않고 닫는다. 이미 열려 있으면 그 상태 그대로 읽고 닫지 않는다.
///
/// 메뉴: Tools/CrimeScene/Project Audit → Temp/ProjectAudit/ProjectAudit.md
/// 배치모드: Unity.exe -batchmode -quit -nographics -projectPath &lt;프로젝트&gt; -executeMethod ProjectAudit.RunBatch -logFile &lt;로그&gt; [-auditOut &lt;폴더&gt;]
///   → Logs/ProjectAudit/ProjectAudit.md. 에디터가 종료할 때 Temp 를 지우므로 배치모드는 Logs 에 쓴다(둘 다 git 이 무시한다)
/// 에디터 전용이다. Assets/Jeong/Editor/ 에 있으므로 플레이어 빌드에는 들어가지 않는다.
/// </summary>
public static class ProjectAudit
{
    private const string MenuOutputFolder = "Temp/ProjectAudit";
    private const string BatchOutputFolder = "Logs/ProjectAudit";
    private const string OutputArgument = "-auditOut";
    private const string OutputFileName = "ProjectAudit.md";
    private const string MainScenePath = "Assets/Main/Main_Scene.unity";
    private const string StandalonePlatform = "Standalone";
    private const string MainOwner = "통합(Main)";
    private const string ToolPath = "Assets/Jeong/Editor/ProjectAudit.cs"; // 이 파일. 자기 문자열 표가 '참조' 로 잡히지 않게 뺀다

    private const int RecentDays = 7;                    // 이 기간 안에 커밋된 것은 진행 중 작업으로 보고 '보류'
    private const int MaxListed = 4;                     // 표 한 칸에 늘어놓는 개수
    private const long BigFileBytes = 10L * 1024 * 1024; // 10 MB
    private const int BigTextureSize = 4096;
    private const float LongClipSeconds = 30f;
    private const float PcmWarnSeconds = 5f;
    private const int StaticCandidateVertices = 2000;    // Static 꺼진 큰 메시(참고) 기준
    private const int TopTextures = 30;
    private const int TopAudio = 15;
    private const int TopMeshes = 20;
    private const int UnloadEvery = 64;                  // 에셋을 이만큼 읽을 때마다 메모리를 비운다

    // 담당은 폴더로 정한다 (CLAUDE.md 2절). 위에서부터 먼저 맞는 것
    private static readonly (string Prefix, string Name)[] Owners =
    {
        ("Assets/Jeong/", "정서윤"),
        ("Assets/Jiho/", "한지호"),
        ("Assets/Sleepyeon/", "김서연"),
        ("Assets/Yeonju/", "채연주"),
        ("Assets/Main/", MainOwner),
        ("Assets/Resources/", "공용 Resources"),
        ("Assets/Assets/", "서드파티(seo 팩 등)"),
        ("Assets/etc/", "서드파티(etc)"),
        ("Packages/", "패키지"),
    };

    // 서드파티 스크립트는 분류하지 않고 개수만 센다 (명세 3-1)
    private static readonly string[] ThirdPartyPrefixes = { "Assets/Assets/", "Assets/etc/" };

    // 중복 의심(D). 문서에 이미 적힌 것 + 코드를 읽고 더한 것. 왼쪽이 정리 쪽으로 보이는 파일
    private static readonly (string AssetPath, string Other, string Note)[] DuplicateSuspects =
    {
        ("Assets/Yeonju/AudioSystem.cs", "AudioManager", "BGM·앰비언스·SFX 싱글톤이 두 벌 (205_audio_sequence.md L2)"),
        ("Assets/Yeonju/PhoneSequence.cs", "PhoneTrigger", "전화벨·M 수신의 구버전 (205 L2)"),
        ("Assets/Yeonju/ConsoleToUI.cs", null, "모든 Debug.Log 를 화면 자막으로 띄움 — 디버그 로그가 플레이어에게 보임 (205)"),
        ("Assets/Sleepyeon/SourceCode/Stopwatch.cs", "FieldRoomTimer", "현장 제한 시간 — 240초 카운트다운 vs 방별 2분 (Field_Flow_Timer.md)"),
        ("Assets/Sleepyeon/SourceCode/MouseInteractor1.cs", "CanvasMouseController", "커서 이미지·표시 설정이 겹침, 파일명≠클래스명 (204 M4)"),
        ("Assets/Sleepyeon/SourceCode/DoorController.cs", "FieldInteractable", "문 회전 — FieldInteractable(Rotate) 와 역할이 겹침 (참고)"),
    };

    // 스크립트를 품을 수 있는 에셋 (씬은 따로 본다)
    private static readonly HashSet<string> HolderExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".prefab", ".asset", ".controller", ".overridecontroller", ".playable", ".mixer", ".signal",
    };

    // 계층·프리팹 연결용 내부 참조. 이것까지 세면 모든 자식이 부모에게 '참조됨' 이 된다
    private static readonly HashSet<string> IgnoredProperties = new HashSet<string>
    {
        "m_GameObject", "m_Father", "m_Children", "m_Script",
        "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset", "m_PrefabInternal", "m_PrefabParentObject",
    };

    private static readonly Regex DeclRegex = new Regex(@"\b(?:class|struct|enum|interface)\s+([A-Za-z_][A-Za-z0-9_]*)");
    private static readonly Regex NamespaceTail = new Regex(@"\bnamespace\s+[A-Za-z_][\w.]*\s*$");
    private static readonly Regex MonoBehaviourBase = new Regex(@":\s*MonoBehaviour\b");
    private static readonly Regex PracticeScene = new Regex(@"field_?practice", RegexOptions.IgnoreCase);

    private static readonly MethodInfo SourceSizeMethod = typeof(TextureImporter).GetMethod(
        "GetSourceTextureWidthAndHeight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
        null, new[] { typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }, null);

    private static readonly MethodInfo StorageSizeMethod = typeof(Editor).Assembly.GetType("UnityEditor.TextureUtil")?.GetMethod(
        "GetStorageMemorySizeLong", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
        null, new[] { typeof(Texture) }, null);

    private static readonly Dictionary<string, string> GitCache = new Dictionary<string, string>();

    private sealed class ScriptInfo
    {
        public string AssetPath;
        public string Owner;
        public bool EditorOnly;
        public string Code = "";                                   // 주석·문자열을 걷어 낸 코드
        public List<string> Strings = new List<string>();          // 문자열 리터럴 내용
        public List<string> TopTypes = new List<string>();         // 최상위(네임스페이스 바로 아래) 타입
        public HashSet<string> AllTypes = new HashSet<string>();   // 중첩 포함 모든 선언 타입
        public bool ClassMismatch;
        public string LastCommit = "";
        public bool Recent;

        public int BuildRootCount;
        public List<string> Scenes = new List<string>();           // 이 스크립트가 (재귀 의존으로) 들어 있는 씬
        public List<string> OutsideHolders = new List<string>();   // 빌드 밖 씬·프리팹·에셋
        public List<string> CodeReferrers = new List<string>();
        public List<string> StringReferrers = new List<string>();

        public string Category;                                    // A, B, C, E
        public string Reason = "";
        public string Risk = "";
        public string Duplicate = "";
    }

    private sealed class OwnerTally
    {
        public int ScriptC;
        public int ScriptHold;
        public int ScriptB;
        public int ScriptD;
        public int SceneCandidate;
        public int SceneHold;
        public int MainObject;
        public int MainObjectHold;
    }

    private sealed class RefSummary
    {
        public int Count;
        public string First;
    }

    private sealed class TexRow
    {
        public string AssetPath;
        public string Type;
        public string Compression;
        public string Format = "?";
        public long FileBytes;
        public long Memory;
        public int SrcW;
        public int SrcH;
        public int W;
        public int H;
        public int MaxSize;
        public bool Mip;
        public bool ReadWrite;
        public string Flags = "";
        public string Recommend = "";
    }

    private sealed class ZoneStat
    {
        public int Objects;
        public int Renderers;
        public long Vertices;
        public int RealtimeLights;
        public int ShadowLights;
        public int Canvases;
    }

    private sealed class MeshUse
    {
        public Mesh Mesh;
        public int Instances;
        public int ActiveInstances;
        public HashSet<string> Zones = new HashSet<string>();
    }

    [MenuItem("Tools/CrimeScene/Project Audit")]
    public static void RunFromMenu()
    {
        string path = Run(MenuOutputFolder);
        EditorUtility.RevealInFinder(path);
    }

    /// <summary>배치모드 진입점. 성공하면 종료 코드 0, 예외면 1. -auditOut &lt;폴더&gt; 로 출력 폴더를 바꿀 수 있다</summary>
    public static void RunBatch()
    {
        int exitCode = 0;
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, OutputArgument);
            Run(index >= 0 && index + 1 < args.Length ? args[index + 1] : BatchOutputFolder);
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProjectAudit] 실패 — {e}");
            exitCode = 1;
        }
        EditorApplication.Exit(exitCode);
    }

    private static string Run(string outputFolder)
    {
        DateTime now = DateTime.Now;
        GitCache.Clear();
        var summary = new List<string>();
        var tally = new Dictionary<string, OwnerTally>();
        Debug.Log("[ProjectAudit] 시작");

        // 1. 스크립트를 읽고 코드 참조를 찾는다
        var scripts = new List<ScriptInfo>();
        var thirdParty = new List<string>();
        foreach (string path in FindPaths("t:MonoScript", ".cs"))
        {
            if (IsThirdParty(path)) thirdParty.Add(path);
            else scripts.Add(ReadScript(path, now));
        }
        Dictionary<string, ScriptInfo> byPath = scripts.ToDictionary(s => s.AssetPath);
        FindCodeReferences(scripts);
        Debug.Log($"[ProjectAudit] 스크립트 {scripts.Count}개 (서드파티 {thirdParty.Count}개 별도)");

        // 2. 빌드 경로 = 빌드 씬 + Resources 아래 에셋의 재귀 의존
        List<string> buildScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
            .Select(s => s.path).ToList();
        List<string> resourceAssets = AssetDatabase.GetAllAssetPaths().Where(IsResourceAsset).OrderBy(p => p, StringComparer.Ordinal).ToList();
        List<string> buildRoots = buildScenes.Concat(resourceAssets).ToList();
        HashSet<string> buildDeps = Dependencies(buildRoots);
        HashSet<string> resourceDeps = Dependencies(resourceAssets);
        foreach (string root in buildRoots)
        {
            foreach (string dep in AssetDatabase.GetDependencies(root, true))
            {
                if (byPath.TryGetValue(dep, out ScriptInfo hit)) hit.BuildRootCount++;
            }
        }
        Debug.Log($"[ProjectAudit] 빌드 루트 {buildRoots.Count}개(씬 {buildScenes.Count}, Resources {resourceAssets.Count}), 의존 {buildDeps.Count}개");

        // 3. 모든 씬, 그리고 빌드 밖에서 스크립트를 품은 에셋
        List<string> scenes = FindPaths("t:Scene", ".unity");
        var sceneDeps = new Dictionary<string, HashSet<string>>();
        foreach (string scene in scenes) sceneDeps[scene] = Dependencies(new List<string> { scene });
        var usedByScenes = new HashSet<string>(sceneDeps.Values.SelectMany(d => d));

        foreach (ScriptInfo s in scripts)
        {
            s.Scenes = scenes.Where(sc => sceneDeps[sc].Contains(s.AssetPath)).ToList();
            foreach (string sc in s.Scenes)
            {
                if (!buildScenes.Contains(sc)) s.OutsideHolders.Add(sc);
            }
        }

        foreach (string asset in AssetDatabase.GetAllAssetPaths().Where(IsHolderAsset).OrderBy(p => p, StringComparer.Ordinal))
        {
            if (buildDeps.Contains(asset)) continue;
            foreach (string dep in AssetDatabase.GetDependencies(asset, false))
            {
                if (dep == asset || !byPath.TryGetValue(dep, out ScriptInfo held)) continue;
                held.OutsideHolders.Add(usedByScenes.Contains(asset) ? asset : asset + " (어느 씬에도 없음)");
            }
        }

        Classify(scripts, byPath, buildDeps);

        // 코드 문자열 리터럴 — 씬 이름·오브젝트 이름을 문자열로 부르는지 본다
        var literalNames = new HashSet<string>(StringComparer.Ordinal);
        var literals = new List<(string File, string Text)>();
        foreach (ScriptInfo s in scripts)
        {
            if (s.AssetPath == ToolPath) continue;
            foreach (string literal in s.Strings)
            {
                literals.Add((s.AssetPath, literal));
                literalNames.Add(literal);
                foreach (string part in literal.Split('/'))
                {
                    if (part.Length > 0) literalNames.Add(part);
                }
            }
        }

        var scriptSection = new StringBuilder();
        var sceneSection = new StringBuilder();
        var objectSection = new StringBuilder();
        var assetPerfSection = new StringBuilder();
        var scenePerfSection = new StringBuilder();
        var buildSizeSection = new StringBuilder();

        WriteScripts(scriptSection, scripts, thirdParty, buildDeps, tally, summary);
        WriteScenes(sceneSection, scenes, sceneDeps, buildScenes, resourceDeps, byPath, literals, now, tally, summary);

        // 4. 성능(에셋) — 메인 씬을 열기 전에 해서 읽은 에셋을 비울 수 있게 한다
        WriteAssetPerformance(assetPerfSection, buildSizeSection, buildDeps, summary);

        // 5. 메인 씬
        List<Type> singletonTypes = scripts
            .Select(s => AssetDatabase.LoadAssetAtPath<MonoScript>(s.AssetPath))
            .Where(ms => ms != null && ms.GetClass() != null && typeof(MonoBehaviour).IsAssignableFrom(ms.GetClass()) && HasStaticInstance(ms.GetClass()))
            .Select(ms => ms.GetClass()).ToList();
        AuditMainScene(objectSection, scenePerfSection, literalNames, singletonTypes, now, tally, summary);

        // 6. 파일로 쓴다
        var report = new StringBuilder();
        report.AppendLine("# ProjectAudit 결과");
        report.AppendLine();
        report.AppendLine($"- 생성 {now:yyyy-MM-dd HH:mm} · HEAD `{Git("rev-parse --short HEAD") ?? "?"}` · Unity {Application.unityVersion}");
        report.AppendLine("- 도구 `Assets/Jeong/Editor/ProjectAudit.cs` (명세 `Docs/Specs/Project_Audit.md`). 조사만 하고 아무것도 바꾸지 않는다");
        report.AppendLine();
        WriteSummary(report, tally, summary);
        report.AppendLine("## 1. 스크립트 (3-1)").AppendLine().Append(scriptSection);
        report.AppendLine("## 2. 씬 (3-2)").AppendLine().Append(sceneSection);
        report.AppendLine("## 3. 메인 씬 오브젝트 (3-3)").AppendLine().Append(objectSection);
        report.AppendLine("## 4. 성능 점검 (3-4, 정적)").AppendLine().Append(assetPerfSection).Append(scenePerfSection).Append(buildSizeSection);

        Directory.CreateDirectory(outputFolder);
        string outputPath = Path.GetFullPath(Path.Combine(outputFolder, OutputFileName));
        File.WriteAllText(outputPath, report.ToString(), new UTF8Encoding(false));
        Debug.Log($"[ProjectAudit] 완료 → {outputPath}");
        return outputPath;
    }

    // ───────────────────────────── 스크립트 ─────────────────────────────

    private static ScriptInfo ReadScript(string path, DateTime now)
    {
        var info = new ScriptInfo
        {
            AssetPath = path,
            Owner = OwnerOf(path),
            EditorOnly = path.Contains("/Editor/"),
        };

        string source = File.ReadAllText(path);
        var code = new StringBuilder(source.Length);
        Lex(source, code, info.Strings);
        info.Code = code.ToString();
        info.TopTypes = TopLevelTypes(info.Code);
        foreach (Match m in DeclRegex.Matches(info.Code)) info.AllTypes.Add(m.Groups[1].Value);

        // MonoBehaviour 인데 파일명과 같은 클래스가 없으면 컴포넌트로 붙일 수 없다
        MonoScript monoScript = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
        info.ClassMismatch = monoScript != null && monoScript.GetClass() == null && MonoBehaviourBase.IsMatch(info.Code);

        info.LastCommit = GitLastCommit(path);
        info.Recent = IsRecent(info.LastCommit, now);
        return info;
    }

    /// <summary>
    /// 다른 스크립트가 이 파일의 최상위 타입 이름을 쓰는지(단어 경계). 자기 파일은 뺀다.
    /// 참조하는 쪽이 같은 이름의 타입을 스스로 선언했으면(중첩 ItemData 등) 그 이름은 그 파일에서 세지 않는다.
    /// </summary>
    private static void FindCodeReferences(List<ScriptInfo> scripts)
    {
        foreach (ScriptInfo target in scripts)
        {
            foreach (ScriptInfo other in scripts)
            {
                if (other == target || other.AssetPath == ToolPath) continue;
                List<string> names = target.TopTypes.Where(t => !other.AllTypes.Contains(t)).ToList();
                if (names.Count == 0) continue;

                var word = new Regex(@"\b(?:" + string.Join("|", names.Select(Regex.Escape)) + @")\b");
                if (word.IsMatch(other.Code)) target.CodeReferrers.Add(other.AssetPath);
                if (other.Strings.Any(s => word.IsMatch(s))) target.StringReferrers.Add(other.AssetPath);
            }
        }
    }

    /// <summary>
    /// A: 빌드 경로 의존에 있음(또는 A 스크립트가 코드로 씀) / B: 빌드 밖에만 붙음(또는 B 가 코드로 씀)
    /// C: 어디에도 안 붙고 쓰이는 코드의 참조도 없음(후보) / E: 에디터 전용. D(중복 의심)는 분류와 따로 붙인다
    /// </summary>
    private static void Classify(List<ScriptInfo> scripts, Dictionary<string, ScriptInfo> byPath, HashSet<string> buildDeps)
    {
        foreach (ScriptInfo s in scripts)
        {
            if (s.EditorOnly)
            {
                s.Category = "E";
                s.Reason = "에디터 전용(Editor 폴더)";
            }
            else if (buildDeps.Contains(s.AssetPath))
            {
                s.Category = "A";
                s.Reason = $"빌드 경로 루트 {s.BuildRootCount}곳";
            }
        }
        Propagate(scripts, byPath, "A");

        foreach (ScriptInfo s in scripts)
        {
            if (s.Category != null || s.OutsideHolders.Count == 0) continue;
            s.Category = "B";
            s.Reason = "빌드 밖에만 붙음";
        }
        Propagate(scripts, byPath, "B");

        foreach (ScriptInfo s in scripts)
        {
            if (s.Category != null) continue;
            s.Category = "C";
            s.Reason = s.CodeReferrers.Count == 0
                ? "붙은 곳 0 · 빌드 경로 0 · 코드 참조 0"
                : "붙은 곳 0 · 빌드 경로 0 · 참조는 후보·에디터 코드뿐";
        }

        foreach (ScriptInfo s in scripts)
        {
            switch (s.Category)
            {
                case "C":
                    if (s.Recent) s.Risk = $"보류(최근 {RecentDays}일 수정)";
                    else if (s.CodeReferrers.Count > 0) s.Risk = "확인 필요(후보·에디터 코드가 참조)";
                    else if (s.StringReferrers.Count > 0) s.Risk = "확인 필요(문자열에 이름)";
                    else s.Risk = "확실";
                    break;
                case "B":
                    if (s.Recent) s.Risk = $"보류(최근 {RecentDays}일 수정)";
                    else if (s.Scenes.Any(IsPracticeScene)) s.Risk = "보류(연습 씬)";
                    else s.Risk = "확인 필요(붙은 씬·프리팹을 지우면 후보)";
                    break;
                default:
                    s.Risk = "—";
                    break;
            }

            foreach ((string assetPath, string other, string note) in DuplicateSuspects)
            {
                if (assetPath == s.AssetPath) s.Duplicate = other == null ? note : $"↔ {other}: {note}";
            }
        }
    }

    private static void Propagate(List<ScriptInfo> scripts, Dictionary<string, ScriptInfo> byPath, string category)
    {
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (ScriptInfo s in scripts)
            {
                if (s.Category != null) continue;
                string via = s.CodeReferrers.FirstOrDefault(r => byPath.TryGetValue(r, out ScriptInfo o) && o.Category == category);
                if (via == null) continue;
                s.Category = category;
                s.Reason = $"코드 참조({category}): {Path.GetFileName(via)}";
                changed = true;
            }
        }
    }

    private static void WriteScripts(StringBuilder sb, List<ScriptInfo> scripts, List<string> thirdParty, HashSet<string> buildDeps,
        Dictionary<string, OwnerTally> tally, List<string> summary)
    {
        sb.AppendLine("분류: **A** 빌드에서 쓰임 · **B** 빌드 밖에서만 쓰임 · **C** 어디에도 안 붙고 쓰이는 코드의 참조도 없음(후보) · **E** 에디터 전용 · **D** 중복 의심(분류와 함께 표시)");
        sb.AppendLine();
        sb.AppendLine("- 빌드 경로 = 빌드 씬과 `Resources/` 아래 에셋의 `AssetDatabase.GetDependencies(…, true)`. '빌드 루트' 는 그 스크립트를 품은 루트(씬·Resources 에셋) 수");
        sb.AppendLine("- 코드 참조 = 주석·문자열을 걷어 낸 다른 스크립트에 최상위 타입 이름이 단어로 나옴. A 가 코드로 쓰는 스크립트는 A, B 가 쓰는 것은 B 로 넘긴다");
        sb.AppendLine("- 문자열 = 다른 스크립트의 문자열 리터럴에 타입 이름이 나옴(로그 접두어 포함). C 의 위험도에만 쓴다");
        sb.AppendLine();

        foreach (IGrouping<string, ScriptInfo> group in scripts.GroupBy(s => s.Owner).OrderBy(g => OwnerOrder(g.Key)))
        {
            sb.AppendLine($"### {group.Key} ({group.Count()}개)").AppendLine();
            Table(sb,
                new[] { "파일", "분류", "위험도", "빌드 루트", "근거", "빌드 밖 붙은 곳", "코드 참조", "문자열", "최근 커밋", "비고" },
                group.OrderBy(s => CategoryOrder(s.Category)).ThenBy(s => s.AssetPath, StringComparer.Ordinal).Select(s => new[]
                {
                    Code(s.AssetPath.Substring("Assets/".Length)),
                    s.Category + (s.Duplicate.Length > 0 ? "·D" : ""),
                    s.Risk,
                    s.BuildRootCount.ToString(),
                    s.Reason,
                    Short(s.OutsideHolders),
                    Short(s.CodeReferrers.Select(p => Path.GetFileName(p))),
                    Short(s.StringReferrers.Select(p => Path.GetFileName(p))),
                    s.LastCommit,
                    Join("; ", s.Duplicate, s.ClassMismatch ? "파일명≠클래스명 — 컴포넌트로 못 붙임" : ""),
                }));
        }

        foreach (ScriptInfo s in scripts)
        {
            OwnerTally t = TallyOf(tally, s.Owner);
            if (s.Category == "C" && s.Risk.StartsWith("보류")) t.ScriptHold++;
            else if (s.Category == "C") t.ScriptC++;
            if (s.Category == "B") t.ScriptB++;
            if (s.Duplicate.Length > 0) t.ScriptD++;
        }

        int thirdInBuild = thirdParty.Count(buildDeps.Contains);
        sb.AppendLine($"### 서드파티 ({thirdParty.Count}개, 분류하지 않음)").AppendLine();
        foreach (IGrouping<string, string> group in thirdParty.GroupBy(p => ThirdPartyFolder(p)).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            sb.AppendLine($"- `{group.Key}` {group.Count()}개 (빌드 경로 {group.Count(buildDeps.Contains)}개)");
        }
        sb.AppendLine();

        summary.Add($"스크립트 {scripts.Count}개: A {Count(scripts, "A")} · B {Count(scripts, "B")} · C {Count(scripts, "C")} · E {Count(scripts, "E")} · D(중복 의심) {scripts.Count(s => s.Duplicate.Length > 0)} — 서드파티 {thirdParty.Count}개 별도(빌드 경로 {thirdInBuild})");
        summary.Add($"C 위험도: 확실 {scripts.Count(s => s.Category == "C" && s.Risk == "확실")} · 확인 필요 {scripts.Count(s => s.Category == "C" && s.Risk.StartsWith("확인"))} · 보류 {scripts.Count(s => s.Category == "C" && s.Risk.StartsWith("보류"))}");
    }

    // ───────────────────────────── 씬 ─────────────────────────────

    private static void WriteScenes(StringBuilder sb, List<string> scenes, Dictionary<string, HashSet<string>> sceneDeps, List<string> buildScenes,
        HashSet<string> resourceDeps, Dictionary<string, ScriptInfo> byPath, List<(string File, string Text)> literals, DateTime now,
        Dictionary<string, OwnerTally> tally, List<string> summary)
    {
        sb.AppendLine("- '그 씬에만' = 프로젝트 스크립트 중 다른 어느 씬에도, `Resources/` 의존에도 없는 것");
        sb.AppendLine("- 연습 씬(`FieldPractice`·`fieldpractice` 사본)은 팀원 방 작업이 끝날 때까지 필요하므로 후보여도 **보류**");
        sb.AppendLine("- 문자열 = 코드 문자열 리터럴에 씬 이름이 나옴(`SceneManager.LoadScene(\"…\")` 등)");
        sb.AppendLine();

        int candidates = 0;
        int holds = 0;
        var rows = new List<string[]>();
        foreach (string scene in scenes.OrderBy(s => OwnerOrder(OwnerOf(s))).ThenBy(s => s, StringComparer.Ordinal))
        {
            bool inBuild = buildScenes.Contains(scene);
            string owner = OwnerOf(scene);
            string last = GitLastCommit(scene);
            string sceneName = Path.GetFileNameWithoutExtension(scene);

            List<ScriptInfo> inScene = sceneDeps[scene].Where(byPath.ContainsKey).Select(p => byPath[p]).ToList();
            List<string> onlyHere = inScene
                .Where(s => s.Scenes.Count == 1 && !resourceDeps.Contains(s.AssetPath))
                .Select(s => Path.GetFileNameWithoutExtension(s.AssetPath)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            List<string> mentions = literals
                .Where(l => l.Text == sceneName || l.Text == scene || l.Text.EndsWith("/" + sceneName, StringComparison.Ordinal))
                .Select(l => Path.GetFileName(l.File)).Distinct().ToList();

            string verdict;
            string risk;
            if (inBuild)
            {
                verdict = "빌드";
                risk = "—";
            }
            else if (IsPracticeScene(scene))
            {
                verdict = "후보";
                risk = "보류(연습 씬)";
                holds++;
                TallyOf(tally, owner).SceneHold++;
            }
            else
            {
                verdict = "후보";
                if (IsRecent(last, now)) risk = $"보류(최근 {RecentDays}일 수정)";
                else if (mentions.Count > 0) risk = "확인 필요(문자열에 이름)";
                else risk = "확실";

                if (risk.StartsWith("보류"))
                {
                    holds++;
                    TallyOf(tally, owner).SceneHold++;
                }
                else
                {
                    candidates++;
                    TallyOf(tally, owner).SceneCandidate++;
                }
            }

            rows.Add(new[]
            {
                Code(scene.Substring("Assets/".Length)),
                inBuild ? "예" : "",
                owner,
                last,
                MB(FileSize(scene)),
                $"{inScene.Count} ({onlyHere.Count})",
                Short(onlyHere, 6),
                verdict,
                risk,
                Short(mentions),
            });
        }

        Table(sb, new[] { "씬", "빌드", "담당", "마지막 커밋", "크기", "스크립트(그 씬에만)", "그 씬에만 쓰이는 스크립트", "판정", "위험도", "문자열" }, rows);
        summary.Add($"씬 {scenes.Count}개: 빌드 {buildScenes.Count} · 후보 {candidates} · 보류 {holds}");
    }

    // ───────────────────────────── 메인 씬 ─────────────────────────────

    private static void AuditMainScene(StringBuilder objects, StringBuilder perf, HashSet<string> literalNames, List<Type> singletonTypes,
        DateTime now, Dictionary<string, OwnerTally> tally, List<string> summary)
    {
        if (!File.Exists(MainScenePath))
        {
            objects.AppendLine($"`{MainScenePath}` 가 없다.").AppendLine();
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(MainScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
        bool dirtyBefore = scene.isDirty;

        try
        {
            AuditOpenScene(scene, objects, perf, literalNames, singletonTypes, now, tally, summary);
        }
        finally
        {
            bool dirtyAfter = scene.isDirty;
            string state = openedHere
                ? $"추가(Additive)로 열고 저장하지 않고 닫음 · 열기 직후 isDirty={dirtyBefore}, 조사 뒤 isDirty={dirtyAfter}"
                : $"이미 열려 있던 씬을 그대로 읽음(닫지 않음) · isDirty={dirtyAfter}";
            summary.Add($"메인 씬 열기: {state}");
            if (openedHere && !EditorSceneManager.CloseScene(scene, true))
            {
                Debug.LogWarning("[ProjectAudit] 메인 씬을 닫지 못했습니다. 저장하지 말고 닫으세요.");
            }
        }
    }

    private static void AuditOpenScene(Scene scene, StringBuilder objects, StringBuilder perf, HashSet<string> literalNames, List<Type> singletonTypes,
        DateTime now, Dictionary<string, OwnerTally> tally, List<string> summary)
    {
        var all = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects()) CollectHierarchy(root.transform, all);

        var pathCache = new Dictionary<GameObject, string>();
        string PathOf(GameObject go)
        {
            if (go == null) return "";
            if (pathCache.TryGetValue(go, out string cached)) return cached;
            string value = go.transform.parent == null ? go.name : PathOf(go.transform.parent.gameObject) + "/" + go.name;
            pathCache[go] = value;
            return value;
        }

        // 1. GameFlowManager.zones 의 roots·player
        var zoneOf = new Dictionary<GameObject, List<string>>();
        var zoneNames = new List<string>();
        foreach (GameObject go in all)
        {
            foreach (GameFlowManager manager in go.GetComponents<GameFlowManager>())
            {
                using (var so = new SerializedObject(manager))
                {
                    SerializedProperty zones = so.FindProperty("zones");
                    if (zones == null || !zones.isArray) continue;
                    for (int i = 0; i < zones.arraySize; i++)
                    {
                        SerializedProperty entry = zones.GetArrayElementAtIndex(i);
                        string zone = ((GameZone)entry.FindPropertyRelative("zone").intValue).ToString();
                        if (!zoneNames.Contains(zone)) zoneNames.Add(zone);

                        SerializedProperty roots = entry.FindPropertyRelative("roots");
                        for (int r = 0; roots != null && r < roots.arraySize; r++)
                        {
                            if (roots.GetArrayElementAtIndex(r).objectReferenceValue is GameObject rootObject) AddToList(zoneOf, rootObject, zone);
                        }
                        if (entry.FindPropertyRelative("player").objectReferenceValue is GameObject player) AddToList(zoneOf, player, zone + "(player)");
                    }
                }
            }
        }

        string ZoneLabel(GameObject go)
        {
            for (Transform t = go.transform; t != null; t = t.parent)
            {
                if (zoneOf.TryGetValue(t.gameObject, out List<string> zones)) return string.Join("·", zones.Select(z => z.Replace("(player)", "")).Distinct());
            }
            return "구역 밖";
        }

        // 2. 씬 안 모든 컴포넌트의 직렬화 참조(ObjectReference 전부 — UnityEvent 대상 포함).
        //    참조하는 쪽이 대상의 하위에 있으면 그 대상과 함께 지워지므로 세지 않는다
        //    문자열 값도 모은다 — 인스펙터에 적은 이름으로 Find 하는 코드가 있다(SuspectSelectRoundGate.doneLabelName 등)
        var refsInto = new Dictionary<GameObject, RefSummary>();
        var sceneStrings = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (GameObject go in all)
        {
            foreach (Component component in go.GetComponents<Component>())
            {
                if (component == null || component is Transform) continue;
                try
                {
                    CollectReferences(component);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[ProjectAudit] {PathOf(go)} 의 {component.GetType().Name} 참조를 읽지 못했습니다 — {e.Message}");
                }
            }
        }

        void CollectReferences(Component component)
        {
            GameObject go = component.gameObject;
            using (var so = new SerializedObject(component))
            {
                SerializedProperty it = so.GetIterator();
                bool enter = true;
                while (it.Next(enter))
                {
                    enter = it.propertyType == SerializedPropertyType.Generic || it.propertyType == SerializedPropertyType.ManagedReference;
                    if (it.propertyType == SerializedPropertyType.String)
                    {
                        string text = it.stringValue;
                        if (string.IsNullOrEmpty(text) || text.Length > 128) continue;
                        string source = $"{PathOf(go)} · {component.GetType().Name}.{it.propertyPath}";
                        if (!sceneStrings.ContainsKey(text)) sceneStrings[text] = source;
                        foreach (string part in text.Split('/'))
                        {
                            if (part.Length > 0 && !sceneStrings.ContainsKey(part)) sceneStrings[part] = source;
                        }
                        continue;
                    }
                    if (it.propertyType != SerializedPropertyType.ObjectReference || IgnoredProperties.Contains(it.name)) continue;

                    Object value = it.objectReferenceValue;
                    if (value == null) continue;
                    GameObject target = value is GameObject g ? g : value is Component c ? c.gameObject : null;
                    if (target == null || target.scene != scene) continue;

                    string from = $"{PathOf(go)} · {component.GetType().Name}.{it.propertyPath}";
                    for (Transform a = target.transform; a != null; a = a.parent)
                    {
                        if (go.transform.IsChildOf(a)) break;
                        if (!refsInto.TryGetValue(a.gameObject, out RefSummary refSummary))
                        {
                            refSummary = new RefSummary { First = from };
                            refsInto[a.gameObject] = refSummary;
                        }
                        refSummary.Count++;
                    }
                }
            }
        }

        // 3. 꺼진 채 저장된 오브젝트 (루트부터). 후보면 그 아래는 후보에 포함되므로 내려가지 않는다
        var inactiveRows = new List<string[]>();
        int candidateCount = 0;
        int usedCount = 0;
        void VisitInactive(GameObject go)
        {
            if (!go.activeSelf)
            {
                string used = null;
                if (zoneOf.TryGetValue(go, out List<string> zones)) used = "구역 " + string.Join("·", zones) + " (GameFlowManager 가 켬)";
                else if (refsInto.TryGetValue(go, out RefSummary refs)) used = $"직렬화 참조 {refs.Count}개 — {refs.First}";

                string prefab = PrefabLabel(go, out string prefabOwner, out string prefabAsset);
                int descendants = go.GetComponentsInChildren<Transform>(true).Length - 1;
                string scriptNames = ScriptNamesInChildren(go);

                if (used == null)
                {
                    // 메인 씬은 거의 매일 커밋되므로 최근 수정 판단은 프리팹 안의 것만 한다
                    string prefabCommit = prefabAsset != null ? GitLastCommit(prefabAsset) : null;
                    string risk;
                    if (prefabCommit != null && IsRecent(prefabCommit, now)) risk = $"보류(프리팹 최근 {RecentDays}일 수정)";
                    else if (HasAnimationAbove(go)) risk = "확인 필요(애니메이터·타임라인 아래)";
                    else if (literalNames.Contains(go.name)) risk = "확인 필요(코드 문자열에 같은 이름)";
                    else if (sceneStrings.TryGetValue(go.name, out string stringSource)) risk = $"확인 필요(인스펙터 문자열에 같은 이름 — {stringSource})";
                    else risk = "확실";

                    string owner = prefabOwner ?? MainOwner;
                    string basis = prefabCommit != null ? $"참조 0 · 구역 아님 · 프리팹 커밋 {prefabCommit}" : "참조 0 · 구역 아님";
                    inactiveRows.Add(new[] { Code(PathOf(go)), "후보", risk, basis, descendants.ToString(), scriptNames, prefab, owner, ZoneLabel(go) });
                    if (risk.StartsWith("보류")) TallyOf(tally, owner).MainObjectHold++;
                    else TallyOf(tally, owner).MainObject++;
                    candidateCount++;
                    return;
                }

                inactiveRows.Add(new[] { Code(PathOf(go)), "쓰임", "—", used, descendants.ToString(), scriptNames, prefab, prefabOwner ?? MainOwner, ZoneLabel(go) });
                usedCount++;
            }

            foreach (Transform child in go.transform) VisitInactive(child.gameObject);
        }
        foreach (GameObject root in scene.GetRootGameObjects()) VisitInactive(root);

        objects.AppendLine($"- 오브젝트 {all.Count}개(꺼진 채 저장 {all.Count(g => !g.activeSelf)}개), 구역 {string.Join("·", zoneNames)}");
        objects.AppendLine("- 쓰임 판정: `GameFlowManager.zones` 의 roots·player 이거나, 씬 안 어떤 컴포넌트의 직렬화 참조(UnityEvent 대상 포함)가 그 오브젝트나 자식을 가리킴(그 오브젝트 하위에서 오는 참조는 제외)");
        objects.AppendLine("- 위험도 '확인 필요': 애니메이터·타임라인이 클립으로 켤 수 있거나, 코드 문자열이나 씬 컴포넌트의 직렬화된 문자열(인스펙터 값)에 같은 이름이 있음(`Find(\"…\")`)");
        objects.AppendLine($"- 위험도 '보류': 그 오브젝트가 든 프리팹이 최근 {RecentDays}일 안에 커밋됨(진행 중 작업). 메인 씬 자체는 거의 매일 커밋되므로 씬에 바로 놓인 것에는 이 기준을 쓰지 않는다");
        objects.AppendLine("- 쓰이는 부모를 코드가 켜도 activeSelf 가 꺼진 자식은 그대로 꺼져 있다 — 그런 자식도 후보로 잡힌다");
        objects.AppendLine("- 프리팹 칸이 있는 것은 프리팹 인스턴스 안이다 — 지우려면 그 프리팹을 고치거나 씬에 제거 오버라이드를 남긴다(통합이 에디터로)");
        objects.AppendLine();
        objects.AppendLine($"### 3-1. 꺼진 채 저장된 오브젝트 — 후보 {candidateCount} · 쓰임 {usedCount}").AppendLine();
        Table(objects, new[] { "경로", "판정", "위험도", "근거", "자식 수", "붙은 스크립트(하위 포함)", "프리팹", "담당", "구역" },
            inactiveRows.OrderBy(r => r[1] == "후보" ? 0 : 1));

        // 4. Missing Script
        var missingRows = new List<string[]>();
        foreach (GameObject go in all)
        {
            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (missing > 0) missingRows.Add(new[] { Code(PathOf(go)), missing.ToString(), go.activeInHierarchy ? "켜짐" : "꺼짐", PrefabLabel(go, out _), ZoneLabel(go) });
        }
        objects.AppendLine($"### 3-2. Missing Script — {missingRows.Count}개 오브젝트").AppendLine();
        Table(objects, new[] { "경로", "개수", "저장 상태", "프리팹", "구역" }, missingRows);

        // 5. 꺼진 컴포넌트
        var disabledRows = new List<string[]>();
        foreach (GameObject go in all)
        {
            foreach (Component component in go.GetComponents<Component>())
            {
                if (component == null) continue;
                bool? enabled = null;
                if (component is Behaviour behaviour) enabled = behaviour.enabled;
                else if (component is Renderer rendererComponent) enabled = rendererComponent.enabled;
                else if (component is Collider colliderComponent) enabled = colliderComponent.enabled;
                if (enabled == false)
                {
                    disabledRows.Add(new[] { Code(PathOf(go)), component.GetType().Name, go.activeInHierarchy ? "켜짐" : "꺼짐", PrefabLabel(go, out _), ZoneLabel(go) });
                }
            }
        }
        objects.AppendLine($"### 3-3. 꺼진 컴포넌트(enabled=false) — {disabledRows.Count}개").AppendLine();
        objects.AppendLine("Behaviour·Renderer·Collider 의 enabled 가 꺼진 채 저장된 것. '오브젝트' 는 그 오브젝트가 저장 시점에 계층에서 켜져 있었는지");
        objects.AppendLine();
        Table(objects, new[] { "경로", "컴포넌트", "오브젝트", "프리팹", "구역" }, disabledRows.OrderBy(r => r[1], StringComparer.Ordinal).ThenBy(r => r[0], StringComparer.Ordinal));

        // 6. 같은 종류가 여럿
        var kinds = new List<(string Label, bool Unique, Func<Component, bool> Match)>
        {
            ("EventSystem", true, c => c.GetType().FullName == "UnityEngine.EventSystems.EventSystem"),
            ("AudioListener", true, c => c is AudioListener),
            ("Camera (MainCamera 태그)", true, c => c is Camera && c.CompareTag("MainCamera")),
            ("Camera (전체)", false, c => c is Camera),
            ("Directional Light", false, c => c is Light l && l.type == LightType.Directional),
            ("Volume", false, c => c.GetType().FullName == "UnityEngine.Rendering.Volume"),
            ("GameFlowManager", true, c => c is GameFlowManager),
        };
        foreach (Type type in singletonTypes.Where(t => t != typeof(GameFlowManager)).OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            kinds.Add((type.Name + " (static Instance)", true, c => c.GetType() == type));
        }

        var kindRows = new List<string[]>();
        foreach ((string label, bool unique, Func<Component, bool> match) in kinds)
        {
            List<Component> found = all.SelectMany(g => g.GetComponents<Component>()).Where(c => c != null && match(c)).ToList();
            if (found.Count == 0) continue;
            string locations = string.Join("<br>", found.Select(c => $"`{PathOf(c.gameObject)}` ({(c.gameObject.activeInHierarchy ? "켜짐" : "꺼짐")}, {ZoneLabel(c.gameObject)})"));
            kindRows.Add(new[] { label, found.Count.ToString(), unique && found.Count > 1 ? "⚠ 여럿" : "", locations });
        }
        objects.AppendLine("### 3-4. 같은 종류가 여럿").AppendLine();
        objects.AppendLine("구역마다 하나씩만 켜지는 것(플레이어별 AudioListener 등)은 정상일 수 있다 — 구역 칸을 같이 본다");
        objects.AppendLine();
        Table(objects, new[] { "종류", "개수", "표시", "위치(저장 상태, 구역)" }, kindRows);

        summary.Add($"메인 씬: 오브젝트 {all.Count} · 꺼진 채 저장된 후보 {candidateCount} (쓰임 {usedCount}) · Missing Script {missingRows.Count}곳 · 꺼진 컴포넌트 {disabledRows.Count}");

        WriteScenePerformance(perf, all, PathOf, ZoneLabel, zoneNames, summary);
    }

    private static void WriteScenePerformance(StringBuilder sb, List<GameObject> all, Func<GameObject, string> pathOf, Func<GameObject, string> zoneLabel,
        List<string> zoneNames, List<string> summary)
    {
        sb.AppendLine("### 4-4. 메인 씬").AppendLine();

        // 구역별 — 한 번에 한 구역만 켜지므로 구역 단위로 본다
        var zoneStats = new Dictionary<string, ZoneStat>();
        var meshUses = new Dictionary<Mesh, MeshUse>();
        var staticCandidates = new List<(GameObject Go, int Vertices)>();
        foreach (GameObject go in all)
        {
            string zone = zoneLabel(go);
            if (!zoneStats.TryGetValue(zone, out ZoneStat stat))
            {
                stat = new ZoneStat();
                zoneStats[zone] = stat;
            }
            stat.Objects++;

            Mesh mesh = MeshOf(go, out bool hasRenderer);
            if (hasRenderer)
            {
                stat.Renderers++;
                if (mesh != null)
                {
                    stat.Vertices += mesh.vertexCount;
                    if (!meshUses.TryGetValue(mesh, out MeshUse use))
                    {
                        use = new MeshUse { Mesh = mesh };
                        meshUses[mesh] = use;
                    }
                    use.Instances++;
                    if (go.activeInHierarchy) use.ActiveInstances++;
                    use.Zones.Add(zone);

                    if (mesh.vertexCount >= StaticCandidateVertices && go.GetComponent<MeshRenderer>() != null && LooksStatic(go)
                        && (GameObjectUtility.GetStaticEditorFlags(go) & StaticEditorFlags.BatchingStatic) == 0)
                    {
                        staticCandidates.Add((go, mesh.vertexCount));
                    }
                }
            }

            foreach (Light light in go.GetComponents<Light>())
            {
                if (light.lightmapBakeType == LightmapBakeType.Baked) continue;
                stat.RealtimeLights++;
                if (light.shadows != LightShadows.None) stat.ShadowLights++;
            }
            foreach (Canvas canvas in go.GetComponents<Canvas>())
            {
                if (IsRootCanvas(canvas)) stat.Canvases++;
            }
        }

        sb.AppendLine("#### 구역별 합계").AppendLine();
        sb.AppendLine("정점은 메시 정점 수의 합(인스턴스마다 더함). 실시간 조명은 Realtime·Mixed, 그림자는 그중 그림자를 켠 것");
        sb.AppendLine();
        Table(sb, new[] { "구역", "오브젝트", "렌더러", "정점", "실시간 조명", "그림자 조명", "루트 Canvas" },
            zoneStats.OrderBy(kv => ZoneOrder(kv.Key, zoneNames)).Select(kv => new[]
            {
                kv.Key, kv.Value.Objects.ToString(), kv.Value.Renderers.ToString(), kv.Value.Vertices.ToString("N0"),
                kv.Value.RealtimeLights.ToString(), kv.Value.ShadowLights.ToString(), kv.Value.Canvases.ToString(),
            }));

        // 조명
        List<Light> lights = all.SelectMany(g => g.GetComponents<Light>()).ToList();
        sb.AppendLine($"#### 조명 — {lights.Count}개").AppendLine();
        Table(sb, new[] { "종류", "전체", "Realtime", "Mixed", "Baked", "그림자 켬(실시간·Mixed)" },
            lights.GroupBy(l => l.type).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal).Select(g => new[]
            {
                g.Key.ToString(), g.Count().ToString(),
                g.Count(l => l.lightmapBakeType == LightmapBakeType.Realtime).ToString(),
                g.Count(l => l.lightmapBakeType == LightmapBakeType.Mixed).ToString(),
                g.Count(l => l.lightmapBakeType == LightmapBakeType.Baked).ToString(),
                g.Count(l => l.lightmapBakeType != LightmapBakeType.Baked && l.shadows != LightShadows.None).ToString(),
            }));

        List<Light> shadowLights = lights.Where(l => l.lightmapBakeType != LightmapBakeType.Baked && l.shadows != LightShadows.None).ToList();
        sb.AppendLine($"그림자를 켠 실시간·Mixed 조명 {shadowLights.Count}개:").AppendLine();
        Table(sb, new[] { "경로", "종류", "베이크", "그림자", "범위", "구역", "저장 상태" },
            shadowLights.Select(l => new[]
            {
                Code(pathOf(l.gameObject)), l.type.ToString(), l.lightmapBakeType.ToString(), l.shadows.ToString(),
                l.type == LightType.Directional ? "—" : l.range.ToString("0.#", CultureInfo.InvariantCulture),
                zoneLabel(l.gameObject), l.gameObject.activeInHierarchy && l.enabled ? "켜짐" : "꺼짐",
            }));

        // 반사 프로브·Canvas·카메라·Volume
        List<ReflectionProbe> probes = all.SelectMany(g => g.GetComponents<ReflectionProbe>()).ToList();
        sb.AppendLine($"#### 반사 프로브 — {probes.Count}개").AppendLine();
        Table(sb, new[] { "경로", "모드", "해상도", "구역", "저장 상태" },
            probes.Select(p => new[] { Code(pathOf(p.gameObject)), p.mode.ToString(), p.resolution.ToString(), zoneLabel(p.gameObject), p.gameObject.activeInHierarchy && p.enabled ? "켜짐" : "꺼짐" }));

        List<Canvas> rootCanvases = all.SelectMany(g => g.GetComponents<Canvas>()).Where(IsRootCanvas).ToList();
        sb.AppendLine($"#### 루트 Canvas — {rootCanvases.Count}개 (Overlay {rootCanvases.Count(c => c.renderMode == RenderMode.ScreenSpaceOverlay)} · Camera {rootCanvases.Count(c => c.renderMode == RenderMode.ScreenSpaceCamera)} · World {rootCanvases.Count(c => c.renderMode == RenderMode.WorldSpace)})").AppendLine();
        Table(sb, new[] { "경로", "모드", "구역", "저장 상태" },
            rootCanvases.Select(c => new[] { Code(pathOf(c.gameObject)), c.renderMode.ToString(), zoneLabel(c.gameObject), c.gameObject.activeInHierarchy && c.enabled ? "켜짐" : "꺼짐" }));

        List<Camera> cameras = all.SelectMany(g => g.GetComponents<Camera>()).ToList();
        sb.AppendLine($"#### 카메라 — {cameras.Count}개").AppendLine();
        Table(sb, new[] { "경로", "태그", "후처리(URP)", "구역", "저장 상태" },
            cameras.Select(c => new[] { Code(pathOf(c.gameObject)), c.tag, CameraPostProcessing(c), zoneLabel(c.gameObject), c.gameObject.activeInHierarchy && c.enabled ? "켜짐" : "꺼짐" }));

        List<Component> volumes = all.SelectMany(g => g.GetComponents<Component>()).Where(c => c != null && c.GetType().FullName == "UnityEngine.Rendering.Volume").ToList();
        sb.AppendLine($"#### 후처리 Volume — {volumes.Count}개").AppendLine();
        Table(sb, new[] { "경로", "전역", "프로필", "구역", "저장 상태" },
            volumes.Select(v => new[]
            {
                Code(pathOf(v.gameObject)),
                MemberValue(v, "isGlobal") is bool global ? (global ? "전역" : "국소") : "?",
                MemberValue(v, "sharedProfile") is Object profile && profile != null ? profile.name : "",
                zoneLabel(v.gameObject),
                v.gameObject.activeInHierarchy && ((Behaviour)v).enabled ? "켜짐" : "꺼짐",
            }));

        // 메시 사용량 (정점 × 인스턴스)
        List<MeshUse> topUses = meshUses.Values.OrderByDescending(u => (long)u.Mesh.vertexCount * u.Instances).Take(TopMeshes).ToList();
        sb.AppendLine($"#### 메시 사용량 상위 {TopMeshes} (정점 × 인스턴스)").AppendLine();
        Table(sb, new[] { "메시", "에셋", "정점", "인스턴스(저장 시 켜짐)", "정점 합", "구역" },
            topUses.Select(u => new[]
            {
                u.Mesh.name, Code(AssetDatabase.GetAssetPath(u.Mesh)), u.Mesh.vertexCount.ToString("N0"),
                $"{u.Instances} ({u.ActiveInstances})", ((long)u.Mesh.vertexCount * u.Instances).ToString("N0"), string.Join("·", u.Zones),
            }));

        // Static 꺼진 정적으로 보이는 큰 메시 (참고)
        sb.AppendLine($"#### 참고: Batching Static 이 꺼진 큰 메시 — 정점 {StaticCandidateVertices:N0} 이상, 리지드바디·애니메이터·자기 스크립트 없음, 상위 {TopMeshes}").AppendLine();
        Table(sb, new[] { "경로", "정점", "구역", "프리팹" },
            staticCandidates.OrderByDescending(x => x.Vertices).Take(TopMeshes).Select(x => new[]
            {
                Code(pathOf(x.Go)), x.Vertices.ToString("N0"), zoneLabel(x.Go), PrefabLabel(x.Go, out _),
            }));

        summary.Add($"메인 씬 성능: 실시간·Mixed 조명 {lights.Count(l => l.lightmapBakeType != LightmapBakeType.Baked)}(그림자 {shadowLights.Count}) · 반사 프로브 {probes.Count} · 루트 Canvas {rootCanvases.Count} · 카메라 {cameras.Count} · Volume {volumes.Count} · Static 꺼진 큰 메시 {staticCandidates.Count}");
    }

    // ───────────────────────────── 성능(에셋) ─────────────────────────────

    private static void WriteAssetPerformance(StringBuilder sb, StringBuilder sizeSb, HashSet<string> buildDeps, List<string> summary)
    {
        List<string> deps = buildDeps.OrderBy(p => p, StringComparer.Ordinal).ToList();
        int loaded = 0;

        // 텍스처
        var textures = new List<TexRow>();
        foreach (string p in deps)
        {
            if (!(AssetImporter.GetAtPath(p) is TextureImporter importer)) continue;

            var row = new TexRow
            {
                AssetPath = p,
                FileBytes = FileSize(p),
                Type = importer.textureType.ToString(),
                Mip = importer.mipmapEnabled,
                ReadWrite = importer.isReadable,
            };
            TryGetSourceSize(importer, out row.SrcW, out row.SrcH);
            TextureImporterPlatformSettings platform = importer.GetPlatformTextureSettings(StandalonePlatform);
            bool overridden = platform != null && platform.overridden;
            row.MaxSize = overridden ? platform.maxTextureSize : importer.maxTextureSize;
            row.Compression = overridden ? "override " + platform.format : importer.textureCompression.ToString();
            if (importer.crunchedCompression) row.Compression += " crunch";

            Texture texture = AssetDatabase.LoadAssetAtPath<Texture>(p);
            if (texture != null)
            {
                row.W = texture.width;
                row.H = texture.height;
                row.Format = texture is Texture2D texture2D ? texture2D.format.ToString() : texture.GetType().Name;
                row.Memory = TextureBytes(texture, row);
            }

            var flags = new List<string>();
            var recommend = new List<string>();
            if (Math.Max(row.W, row.H) >= BigTextureSize)
            {
                flags.Add("4096↑");
                recommend.Add("최대 크기 2048 로");
            }
            if (texture != null && !IsCompressedFormat(row.Format))
            {
                flags.Add("비압축");
                recommend.Add(row.W % 4 == 0 && row.H % 4 == 0 ? "압축(Normal Quality) 켜기" : "크기를 4의 배수로 맞춘 뒤 압축");
            }
            if (row.FileBytes > BigFileBytes)
            {
                flags.Add("10MB↑");
                // 빌드에 들어가는 것은 임포트 결과다. 원본만 크면 저장소만 무겁다
                recommend.Add(row.Memory > 0 && row.Memory < row.FileBytes / 2 ? "원본만 큼(빌드 영향 작음 — 저장소 용량)" : "원본 해상도 줄이기");
            }
            if (row.SrcW > 0 && (!IsPowerOfTwo(row.SrcW) || !IsPowerOfTwo(row.SrcH)))
            {
                flags.Add("NPOT");
                if (row.Type != "Sprite" && row.Type != "GUI") recommend.Add("2의 거듭제곱 크기로");
            }
            if (row.ReadWrite)
            {
                flags.Add("R/W");
                recommend.Add("Read/Write 끄기(메모리 두 배)");
            }
            if (row.Mip && (row.Type == "Sprite" || row.Type == "GUI"))
            {
                flags.Add("UI 밉맵");
                recommend.Add("UI 는 밉맵 끄기");
            }
            row.Flags = string.Join(" ", flags);
            row.Recommend = string.Join(", ", recommend);
            textures.Add(row);

            if (++loaded % UnloadEvery == 0) EditorUtility.UnloadUnusedAssetsImmediate();
        }

        // 성능 점검이므로 런타임에 실제로 드는 임포트 크기순으로 본다(원본 파일 크기는 칸으로 같이 적는다)
        List<TexRow> topTextures = textures.OrderByDescending(t => t.Memory).ThenByDescending(t => t.FileBytes).Take(TopTextures).ToList();
        List<TexRow> flaggedRest = textures.Except(topTextures)
            .Where(t => t.Flags.Contains("4096") || t.Flags.Contains("비압축") || t.Flags.Contains("10MB") || t.Flags.Contains("R/W"))
            .OrderByDescending(t => t.Memory).ToList();

        sb.AppendLine($"### 4-1. 텍스처 — 빌드 경로 {textures.Count}개, 파일 {MB(textures.Sum(t => t.FileBytes))}, 임포트 크기 합 {MB(textures.Sum(t => t.Memory))}").AppendLine();
        sb.AppendLine($"표시 개수: 4096↑ {textures.Count(t => t.Flags.Contains("4096"))} · 비압축 {textures.Count(t => t.Flags.Contains("비압축"))} · 10MB↑ {textures.Count(t => t.Flags.Contains("10MB"))} · NPOT {textures.Count(t => t.Flags.Contains("NPOT"))} · R/W {textures.Count(t => t.Flags.Contains("R/W"))} · UI 밉맵 {textures.Count(t => t.Flags.Contains("UI 밉맵"))}");
        sb.AppendLine();
        sb.AppendLine($"'임포트 크기' 는 Standalone 기준 임포트 결과 크기(인스펙터 하단 값과 같은 방식, R/W 가 켜져 있으면 CPU 사본만큼 더 든다). 임포트 크기순 상위 {TopTextures}:");
        sb.AppendLine();
        string[] texHead = { "텍스처", "종류", "원본", "임포트", "최대", "압축 설정", "형식", "밉맵", "R/W", "파일", "임포트 크기", "표시", "권장" };
        Table(sb, texHead, topTextures.Select(TextureCells));
        sb.AppendLine($"상위 {TopTextures} 밖에서 4096↑·비압축·10MB↑·R/W 로 표시된 것 {flaggedRest.Count}개 (임포트 크기순):").AppendLine();
        Table(sb, texHead, flaggedRest.Select(TextureCells));

        // 오디오
        var audioRows = new List<(string AssetPath, float Length, long Bytes, string LoadType, string Compression, float Quality, bool Mono, string Flags, string Recommend)>();
        foreach (string p in deps)
        {
            if (!(AssetImporter.GetAtPath(p) is AudioImporter importer)) continue;
            AudioImporterSampleSettings settings = importer.ContainsSampleSettingsOverride(StandalonePlatform)
                ? importer.GetOverrideSampleSettings(StandalonePlatform)
                : importer.defaultSampleSettings;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            float length = clip != null ? clip.length : 0f;

            var flags = new List<string>();
            var recommend = new List<string>();
            if (length >= LongClipSeconds && settings.loadType == AudioClipLoadType.DecompressOnLoad)
            {
                flags.Add("긴 소리 Decompress On Load");
                recommend.Add("배경음이면 Streaming, 아니면 Compressed In Memory");
            }
            if (settings.compressionFormat == AudioCompressionFormat.PCM && length >= PcmWarnSeconds)
            {
                flags.Add("PCM");
                recommend.Add("Vorbis 로");
            }
            audioRows.Add((p, length, FileSize(p), settings.loadType.ToString(), settings.compressionFormat.ToString(), settings.quality,
                importer.forceToMono, string.Join(" ", flags), string.Join(", ", recommend)));

            if (++loaded % UnloadEvery == 0) EditorUtility.UnloadUnusedAssetsImmediate();
        }

        var topAudio = audioRows.OrderByDescending(a => a.Bytes).Take(TopAudio).ToList();
        var flaggedAudio = audioRows.Except(topAudio).Where(a => a.Flags.Length > 0).ToList();
        sb.AppendLine($"### 4-2. 오디오 — 빌드 경로 {audioRows.Count}개, 파일 {MB(audioRows.Sum(a => a.Bytes))}").AppendLine();
        sb.AppendLine($"파일 크기순 상위 {TopAudio}{(flaggedAudio.Count > 0 ? $" + 그 밖의 표시된 것 {flaggedAudio.Count}개" : "")}:");
        sb.AppendLine();
        Table(sb, new[] { "오디오", "길이", "파일", "Load Type", "압축", "품질", "모노", "표시", "권장" },
            topAudio.Concat(flaggedAudio).Select(a => new[]
            {
                Code(a.AssetPath), a.Length > 0 ? a.Length.ToString("0.0", CultureInfo.InvariantCulture) + "s" : "?", MB(a.Bytes), a.LoadType, a.Compression,
                a.Compression == "Vorbis" ? a.Quality.ToString("0.00", CultureInfo.InvariantCulture) : "", a.Mono ? "예" : "", a.Flags, a.Recommend,
            }));

        // 메시
        var meshRows = new List<(string AssetPath, int Count, long Vertices, int MaxVertices, string ReadWrite, string Compression, long Bytes)>();
        foreach (string p in deps)
        {
            AssetImporter importer = AssetImporter.GetAtPath(p);
            bool isModel = importer is ModelImporter;
            if (!isModel && AssetDatabase.GetMainAssetTypeAtPath(p) != typeof(Mesh)) continue;
            Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().ToArray();
            if (meshes.Length == 0) continue;

            var model = importer as ModelImporter;
            meshRows.Add((p, meshes.Length, meshes.Sum(m => (long)m.vertexCount), meshes.Max(m => m.vertexCount),
                model != null ? (model.isReadable ? "켜짐" : "") : "—", model != null ? model.meshCompression.ToString() : "—", FileSize(p)));

            if (++loaded % UnloadEvery == 0) EditorUtility.UnloadUnusedAssetsImmediate();
        }

        sb.AppendLine($"### 4-3. 메시 — 빌드 경로 모델·메시 파일 {meshRows.Count}개, 정점 합 {meshRows.Sum(m => m.Vertices):N0}").AppendLine();
        sb.AppendLine($"파일 하나에 든 메시 정점 합 순 상위 {TopMeshes} (씬 안 인스턴스 수를 곱한 값은 4-4)");
        sb.AppendLine();
        Table(sb, new[] { "파일", "메시 수", "정점 합", "가장 큰 메시", "Read/Write", "메시 압축", "파일" },
            meshRows.OrderByDescending(m => m.Vertices).Take(TopMeshes).Select(m => new[]
            {
                Code(m.AssetPath), m.Count.ToString(), m.Vertices.ToString("N0"), m.MaxVertices.ToString("N0"), m.ReadWrite, m.Compression, MB(m.Bytes),
            }));

        EditorUtility.UnloadUnusedAssetsImmediate();

        // 빌드 크기 추정 (원본 파일 크기 합. 실제 빌드는 압축·스트리핑으로 다르다)
        var categories = deps.GroupBy(p => AssetCategory(p)).Select(g => (Name: g.Key, Count: g.Count(), Bytes: g.Sum(p => FileSize(p)))).OrderByDescending(c => c.Bytes).ToList();
        long buildBytes = categories.Sum(c => c.Bytes);
        long assetsBytes = AllAssetsBytes();
        sizeSb.AppendLine($"### 4-5. 빌드 크기 추정 — 빌드 경로 에셋 {deps.Count}개, 원본 합 {MB(buildBytes)}").AppendLine();
        sizeSb.AppendLine($"원본 파일 크기의 합이다. 실제 빌드는 텍스처 압축·오디오 압축·스트리핑으로 달라진다. 참고: `Assets/` 전체 {MB(assetsBytes)} 중 빌드 경로 밖 약 {MB(Math.Max(0, assetsBytes - buildBytes))} (안 쓰는 에셋 전수 조사는 범위 밖)");
        sizeSb.AppendLine();
        Table(sizeSb, new[] { "종류", "개수", "원본 합", "비율" },
            categories.Select(c => new[] { c.Name, c.Count.ToString(), MB(c.Bytes), buildBytes > 0 ? (100.0 * c.Bytes / buildBytes).ToString("0.0", CultureInfo.InvariantCulture) + "%" : "" }));

        // Resources 아래는 코드가 쓰든 말든 통째로 빌드에 들어간다
        var resourceFolders = deps.Where(p => p.Contains("/Resources/"))
            .GroupBy(p => p.Substring(0, p.IndexOf("/Resources/", StringComparison.Ordinal) + "/Resources/".Length))
            .Select(g => (Folder: g.Key, Count: g.Count(), Bytes: g.Sum(p => FileSize(p)))).OrderByDescending(r => r.Bytes).ToList();
        sizeSb.AppendLine("`Resources/` 폴더는 코드가 부르든 말든 안의 에셋이 통째로 빌드에 들어간다. 폴더별(그 안의 에셋이 끌어오는 의존 제외):");
        sizeSb.AppendLine();
        Table(sizeSb, new[] { "폴더", "에셋", "원본 합" }, resourceFolders.Select(r => new[] { Code(r.Folder), r.Count.ToString(), MB(r.Bytes) }));

        // 이름·크기가 같은 파일이 빌드 경로에 여러 벌 (복사본 의심)
        var duplicates = deps.Where(p => !AssetDatabase.IsValidFolder(p) && !p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .GroupBy(p => (Name: Path.GetFileName(p).ToLowerInvariant(), Bytes: FileSize(p)))
            .Where(g => g.Count() > 1 && g.Key.Bytes > 0)
            .OrderByDescending(g => g.Key.Bytes * (g.Count() - 1)).ToList();
        sizeSb.AppendLine($"이름·크기가 같은 파일이 빌드 경로에 여러 벌 — {duplicates.Count}묶음, 남는 사본 합 {MB(duplicates.Sum(g => g.Key.Bytes * (g.Count() - 1)))}:");
        sizeSb.AppendLine();
        Table(sizeSb, new[] { "파일", "벌", "한 벌 크기", "위치" },
            duplicates.Take(TopMeshes).Select(g => new[] { g.Key.Name, g.Count().ToString(), MB(g.Key.Bytes), string.Join("<br>", g.Select(p => Code(p))) }));

        summary.Add($"빌드 경로: 에셋 {deps.Count}개 원본 {MB(buildBytes)} · 텍스처 {textures.Count}(임포트 {MB(textures.Sum(t => t.Memory))}) · 오디오 {audioRows.Count} · 모델 {meshRows.Count}");
    }

    private static string[] TextureCells(TexRow t)
    {
        return new[]
        {
            Code(t.AssetPath), t.Type, t.SrcW > 0 ? $"{t.SrcW}×{t.SrcH}" : "?", t.W > 0 ? $"{t.W}×{t.H}" : "?", t.MaxSize.ToString(),
            t.Compression, t.Format, t.Mip ? "예" : "", t.ReadWrite ? "예" : "", MB(t.FileBytes), MB(t.Memory), t.Flags, t.Recommend,
        };
    }

    // ───────────────────────────── 요약 ─────────────────────────────

    private static void WriteSummary(StringBuilder sb, Dictionary<string, OwnerTally> tally, List<string> summary)
    {
        sb.AppendLine("## 0. 요약").AppendLine();
        foreach (string line in summary) sb.AppendLine("- " + line);
        sb.AppendLine();
        sb.AppendLine("### 담당자별 후보 수").AppendLine();
        sb.AppendLine("스크립트 C·씬 후보는 위험도 '보류' 를 뺀 수, 보류는 따로. 메인 씬 오브젝트는 프리팹 인스턴스 안이면 그 프리팹 담당, 아니면 통합");
        sb.AppendLine();
        Table(sb, new[] { "담당", "스크립트 C", "스크립트 C 보류", "스크립트 B", "중복 의심 D", "씬 후보", "씬 보류", "메인 씬 오브젝트 후보", "메인 씬 오브젝트 보류" },
            tally.OrderBy(kv => OwnerOrder(kv.Key)).Select(kv => new[]
            {
                kv.Key, kv.Value.ScriptC.ToString(), kv.Value.ScriptHold.ToString(), kv.Value.ScriptB.ToString(), kv.Value.ScriptD.ToString(),
                kv.Value.SceneCandidate.ToString(), kv.Value.SceneHold.ToString(), kv.Value.MainObject.ToString(), kv.Value.MainObjectHold.ToString(),
            }));
    }

    // ───────────────────────────── C# 어휘 ─────────────────────────────

    /// <summary>주석을 지우고 문자열 리터럴 내용을 따로 모은다. 보간 문자열의 {식} 은 코드로 남긴다</summary>
    private static void Lex(string src, StringBuilder code, List<string> strings)
    {
        int i = 0;
        int n = src.Length;
        while (i < n)
        {
            char c = src[i];
            char next = i + 1 < n ? src[i + 1] : '\0';

            if (c == '/' && next == '/')
            {
                while (i < n && src[i] != '\n') i++;
                continue;
            }
            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < n && !(src[i] == '*' && i + 1 < n && src[i + 1] == '/')) i++;
                i += 2;
                code.Append(' ');
                continue;
            }
            if (c == '\'')
            {
                i++;
                while (i < n && src[i] != '\'' && src[i] != '\n')
                {
                    if (src[i] == '\\') i++;
                    i++;
                }
                i++;
                code.Append("' '");
                continue;
            }

            int prefix = StringPrefixLength(src, i);
            if (prefix >= 0)
            {
                bool verbatim = prefix > 0 && src.IndexOf('@', i, prefix) >= 0;
                bool interpolated = prefix > 0 && src.IndexOf('$', i, prefix) >= 0;
                i = ReadString(src, i + prefix + 1, verbatim, interpolated, code, strings);
                continue;
            }

            code.Append(c);
            i++;
        }
    }

    /// <summary>i 에서 문자열 리터럴이 시작하면 따옴표 앞 접두어(@·$) 길이, 아니면 -1</summary>
    private static int StringPrefixLength(string src, int i)
    {
        int j = i;
        while (j < src.Length && j - i < 2 && (src[j] == '@' || src[j] == '$')) j++;
        return j < src.Length && src[j] == '"' ? j - i : -1;
    }

    private static int ReadString(string src, int i, bool verbatim, bool interpolated, StringBuilder code, List<string> strings)
    {
        int n = src.Length;
        var text = new StringBuilder();
        while (i < n)
        {
            char d = src[i];
            if (verbatim && d == '"')
            {
                if (i + 1 < n && src[i + 1] == '"')
                {
                    text.Append('"');
                    i += 2;
                    continue;
                }
                i++;
                break;
            }
            if (!verbatim)
            {
                if (d == '\\')
                {
                    if (i + 1 < n) text.Append(src[i + 1]);
                    i += 2;
                    continue;
                }
                if (d == '"')
                {
                    i++;
                    break;
                }
                if (d == '\n') break;
            }
            if (interpolated && d == '{')
            {
                if (i + 1 < n && src[i + 1] == '{')
                {
                    text.Append('{');
                    i += 2;
                    continue;
                }
                i = ReadHole(src, i + 1, code);
                text.Append("{}");
                continue;
            }
            if (interpolated && d == '}' && i + 1 < n && src[i + 1] == '}')
            {
                text.Append('}');
                i += 2;
                continue;
            }
            text.Append(d);
            i++;
        }
        strings.Add(text.ToString());
        code.Append("\"\"");
        return i;
    }

    /// <summary>보간 문자열의 {식}. 식은 코드로 남기고 안의 문자열 리터럴은 건너뛴다</summary>
    private static int ReadHole(string src, int i, StringBuilder code)
    {
        int n = src.Length;
        int depth = 1;
        code.Append(' ');
        while (i < n)
        {
            char h = src[i];
            if (h == '"')
            {
                i++;
                while (i < n && src[i] != '"' && src[i] != '\n')
                {
                    if (src[i] == '\\') i++;
                    i++;
                }
                i++;
                continue;
            }
            if (h == '{') depth++;
            else if (h == '}' && --depth == 0)
            {
                i++;
                break;
            }
            code.Append(h);
            i++;
        }
        code.Append(' ');
        return i;
    }

    /// <summary>네임스페이스 블록 말고는 중괄호 안에 있지 않은 타입 선언</summary>
    private static List<string> TopLevelTypes(string code)
    {
        var result = new List<string>();
        MatchCollection matches = DeclRegex.Matches(code);
        var stack = new Stack<bool>();   // true = namespace 블록
        int nonNamespaceDepth = 0;
        int segmentStart = 0;
        int m = 0;
        for (int i = 0; i < code.Length && m < matches.Count; i++)
        {
            while (m < matches.Count && matches[m].Index == i)
            {
                if (nonNamespaceDepth == 0) result.Add(matches[m].Groups[1].Value);
                m++;
            }

            char c = code[i];
            if (c == '{')
            {
                bool isNamespace = NamespaceTail.IsMatch(code.Substring(segmentStart, i - segmentStart));
                stack.Push(isNamespace);
                if (!isNamespace) nonNamespaceDepth++;
                segmentStart = i + 1;
            }
            else if (c == '}')
            {
                if (stack.Count > 0 && !stack.Pop()) nonNamespaceDepth--;
                segmentStart = i + 1;
            }
            else if (c == ';')
            {
                segmentStart = i + 1;
            }
        }
        return result.Distinct().ToList();
    }

    // ───────────────────────────── 도움 ─────────────────────────────

    private static List<string> FindPaths(string filter, string extension)
    {
        return AssetDatabase.FindAssets(filter, new[] { "Assets" })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Where(p => p.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();
    }

    private static HashSet<string> Dependencies(List<string> roots)
    {
        return roots.Count == 0 ? new HashSet<string>() : new HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true));
    }

    private static bool IsResourceAsset(string path)
    {
        return path.StartsWith("Assets/", StringComparison.Ordinal) && path.Contains("/Resources/") && !path.Contains("/Editor/")
            && !path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && !AssetDatabase.IsValidFolder(path);
    }

    private static bool IsHolderAsset(string path)
    {
        return path.StartsWith("Assets/", StringComparison.Ordinal) && HolderExtensions.Contains(Path.GetExtension(path));
    }

    private static bool IsThirdParty(string path)
    {
        return ThirdPartyPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));
    }

    private static string ThirdPartyFolder(string path)
    {
        string[] parts = path.Split('/');
        return parts.Length > 3 ? string.Join("/", parts.Take(3)) + "/" : path;
    }

    private static bool IsPracticeScene(string path)
    {
        return PracticeScene.IsMatch(path);
    }

    private static string OwnerOf(string path)
    {
        if (string.IsNullOrEmpty(path)) return "기타";
        foreach ((string prefix, string name) in Owners)
        {
            if (path.StartsWith(prefix, StringComparison.Ordinal)) return name;
        }
        return "기타";
    }

    private static int OwnerOrder(string owner)
    {
        for (int i = 0; i < Owners.Length; i++)
        {
            if (Owners[i].Name == owner) return i;
        }
        return Owners.Length;
    }

    private static int CategoryOrder(string category)
    {
        switch (category)
        {
            case "C": return 0;
            case "B": return 1;
            case "A": return 2;
            default: return 3;
        }
    }

    private static int ZoneOrder(string zone, List<string> zoneNames)
    {
        int index = zoneNames.IndexOf(zone);
        return index >= 0 ? index : zoneNames.Count + (zone == "구역 밖" ? 1 : 0);
    }

    private static int Count(List<ScriptInfo> scripts, string category)
    {
        return scripts.Count(s => s.Category == category);
    }

    private static OwnerTally TallyOf(Dictionary<string, OwnerTally> tally, string owner)
    {
        if (!tally.TryGetValue(owner, out OwnerTally value))
        {
            value = new OwnerTally();
            tally[owner] = value;
        }
        return value;
    }

    private static void AddToList(Dictionary<GameObject, List<string>> map, GameObject key, string value)
    {
        if (!map.TryGetValue(key, out List<string> list))
        {
            list = new List<string>();
            map[key] = list;
        }
        if (!list.Contains(value)) list.Add(value);
    }

    private static void CollectHierarchy(Transform transform, List<GameObject> into)
    {
        into.Add(transform.gameObject);
        foreach (Transform child in transform) CollectHierarchy(child, into);
    }

    /// <summary>프리팹 인스턴스 안이면 "프리팹 이름(루트면 그대로, 안쪽이면 '안') (담당)". 아니면 빈 문자열</summary>
    private static string PrefabLabel(GameObject go, out string owner)
    {
        return PrefabLabel(go, out owner, out _);
    }

    /// <summary>위와 같고, 가장 가까운 프리팹 인스턴스 루트의 프리팹 에셋 경로도 돌려준다(없으면 null)</summary>
    private static string PrefabLabel(GameObject go, out string owner, out string assetPath)
    {
        owner = null;
        assetPath = null;
        if (!PrefabUtility.IsPartOfPrefabInstance(go)) return "";
        GameObject instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(go);
        GameObject source = instanceRoot != null ? PrefabUtility.GetCorrespondingObjectFromSource(instanceRoot) : null;
        assetPath = source != null ? AssetDatabase.GetAssetPath(source) : null;
        if (string.IsNullOrEmpty(assetPath))
        {
            assetPath = null;
            return "";
        }
        owner = OwnerOf(assetPath);
        string inside = PrefabUtility.IsAnyPrefabInstanceRoot(go) ? "" : " 안";
        return $"{Path.GetFileNameWithoutExtension(assetPath)}{inside} ({owner})";
    }

    /// <summary>하위까지 붙은 프로젝트 스크립트(네임스페이스 없는 MonoBehaviour) 이름. Missing Script 수도 붙인다</summary>
    private static string ScriptNamesInChildren(GameObject go)
    {
        List<string> names = go.GetComponentsInChildren<MonoBehaviour>(true)
            .Where(mb => mb != null && string.IsNullOrEmpty(mb.GetType().Namespace))
            .Select(mb => mb.GetType().Name).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
        int missing = go.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        return Join(", ", Short(names, 6), missing > 0 ? $"Missing {missing}" : "");
    }

    private static bool HasAnimationAbove(GameObject go)
    {
        for (Transform t = go.transform; t != null; t = t.parent)
        {
            if (t.GetComponent<Animator>() != null || t.GetComponent<Animation>() != null || t.GetComponent<PlayableDirector>() != null) return true;
        }
        return false;
    }

    /// <summary>정적으로 보이는가: 자기에게 프로젝트 스크립트가 없고, 자기·조상에 리지드바디·애니메이터가 없다</summary>
    private static bool LooksStatic(GameObject go)
    {
        if (go.GetComponents<MonoBehaviour>().Any(mb => mb != null && string.IsNullOrEmpty(mb.GetType().Namespace))) return false;
        for (Transform t = go.transform; t != null; t = t.parent)
        {
            if (t.GetComponent<Rigidbody>() != null || t.GetComponent<Animator>() != null || t.GetComponent<Animation>() != null) return false;
        }
        return true;
    }

    private static Mesh MeshOf(GameObject go, out bool hasRenderer)
    {
        // 에디터의 GetComponent 는 없을 때 '가짜 null' 을 줄 수 있어 is 패턴이 아니라 == null 로 본다
        SkinnedMeshRenderer skinned = go.GetComponent<SkinnedMeshRenderer>();
        if (skinned != null)
        {
            hasRenderer = true;
            return skinned.sharedMesh;
        }
        hasRenderer = go.GetComponent<MeshRenderer>() != null;
        MeshFilter filter = go.GetComponent<MeshFilter>();
        return hasRenderer && filter != null ? filter.sharedMesh : null;
    }

    private static bool IsRootCanvas(Canvas canvas)
    {
        for (Transform t = canvas.transform.parent; t != null; t = t.parent)
        {
            if (t.GetComponent<Canvas>() != null) return false;
        }
        return true;
    }

    private static bool HasStaticInstance(Type type)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        return type.GetProperty("Instance", flags) != null || type.GetField("Instance", flags) != null;
    }

    /// <summary>공개 필드나 속성 값. 패키지 버전마다 필드·속성이 달라 둘 다 본다. 없으면 null</summary>
    private static object MemberValue(Component component, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
        FieldInfo field = component.GetType().GetField(name, flags);
        if (field != null) return field.GetValue(component);
        PropertyInfo property = component.GetType().GetProperty(name, flags);
        return property != null && property.GetIndexParameters().Length == 0 ? property.GetValue(component) : null;
    }

    private static string CameraPostProcessing(Camera camera)
    {
        foreach (Component component in camera.GetComponents<Component>())
        {
            if (component == null || component.GetType().FullName != "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData") continue;
            return MemberValue(component, "renderPostProcessing") is bool on ? (on ? "켜짐" : "꺼짐") : "?";
        }
        // URP 추가 데이터가 없으면 기본값(꺼짐)으로 그린다
        return "꺼짐(추가 데이터 없음)";
    }

    private static void TryGetSourceSize(TextureImporter importer, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (SourceSizeMethod == null) return;
        object[] args = { 0, 0 };
        SourceSizeMethod.Invoke(importer, args);
        width = (int)args[0];
        height = (int)args[1];
    }

    /// <summary>임포트 결과 크기. 에디터 내부 TextureUtil 을 못 쓰면 형식·해상도로 어림한다</summary>
    private static long TextureBytes(Texture texture, TexRow row)
    {
        if (StorageSizeMethod != null)
        {
            try
            {
                return (long)StorageSizeMethod.Invoke(null, new object[] { texture });
            }
            catch (Exception)
            {
                // 아래 어림으로 넘어간다
            }
        }
        double bytes = (double)row.W * row.H * BitsPerPixel(row.Format) / 8.0;
        if (row.Mip) bytes *= 4.0 / 3.0;
        return (long)bytes;
    }

    private static float BitsPerPixel(string format)
    {
        if (format.StartsWith("DXT1") || format.StartsWith("BC4") || format.StartsWith("ETC_") || format == "ETC2_RGB") return 4f;
        if (format.StartsWith("DXT5") || format.StartsWith("BC") || format.StartsWith("ETC2") || format.StartsWith("Alpha8") || format == "R8") return 8f;
        if (format == "RGB565" || format.Contains("4444") || format == "R16" || format == "RHalf" || format == "RG16") return 16f;
        if (format == "RGB24") return 24f;
        if (format == "RGBAHalf" || format == "RGFloat") return 64f;
        if (format == "RGBAFloat") return 128f;
        return 32f;
    }

    private static bool IsCompressedFormat(string format)
    {
        return format.StartsWith("DXT") || format.StartsWith("BC") || format.StartsWith("ETC") || format.StartsWith("EAC")
            || format.StartsWith("ASTC") || format.StartsWith("PVRTC");
    }

    private static bool IsPowerOfTwo(int value)
    {
        return value > 0 && (value & (value - 1)) == 0;
    }

    private static string AssetCategory(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".png": case ".jpg": case ".jpeg": case ".tga": case ".psd": case ".tif": case ".tiff":
            case ".exr": case ".hdr": case ".bmp": case ".gif": case ".iff": case ".pict":
                return "텍스처";
            case ".wav": case ".mp3": case ".ogg": case ".aif": case ".aiff": case ".flac":
                return "오디오";
            case ".fbx": case ".obj": case ".blend": case ".dae": case ".3ds": case ".max": case ".ma": case ".mb":
                return "모델";
            case ".mp4": case ".mov": case ".webm": case ".avi": case ".m4v":
                return "영상";
            case ".mat":
                return "재질";
            case ".shader": case ".shadergraph": case ".shadersubgraph": case ".hlsl": case ".cginc": case ".compute":
                return "셰이더";
            case ".unity":
                return "씬";
            case ".prefab":
                return "프리팹";
            case ".cs":
                return "스크립트";
            case ".ttf": case ".otf":
                return "폰트";
            case ".anim": case ".controller": case ".overridecontroller":
                return "애니메이션";
            case ".asset":
                return "애셋(.asset)";
            default:
                return "기타";
        }
    }

    private static long FileSize(string path)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? info.Length : 0;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static long AllAssetsBytes()
    {
        try
        {
            return new DirectoryInfo("Assets").EnumerateFiles("*", SearchOption.AllDirectories)
                .Where(f => !f.Name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)).Sum(f => f.Length);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    /// <summary>"YYYY-MM-DD 이름". git 이 없으면 "?"</summary>
    private static string GitLastCommit(string path)
    {
        string output = Git($"log -1 --format=%ad%x09%an --date=short -- \"{path}\"");
        return string.IsNullOrEmpty(output) ? "?" : output.Replace('\t', ' ');
    }

    private static bool IsRecent(string lastCommit, DateTime now)
    {
        if (lastCommit == null || lastCommit.Length < 10) return false;
        return DateTime.TryParseExact(lastCommit.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
            && (now.Date - date.Date).TotalDays <= RecentDays;
    }

    private static string Git(string arguments)
    {
        if (GitCache.TryGetValue(arguments, out string cached)) return cached;
        string result = null;
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo("git", arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetFullPath("."),
                StandardOutputEncoding = new UTF8Encoding(false),
            };
            using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo))
            {
                result = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit(10000);
            }
        }
        catch (Exception)
        {
            result = null;
        }
        GitCache[arguments] = result;
        return result;
    }

    // ───────────────────────────── Markdown ─────────────────────────────

    private static void Table(StringBuilder sb, string[] head, IEnumerable<string[]> rows)
    {
        sb.Append("| ").Append(string.Join(" | ", head)).AppendLine(" |");
        sb.Append('|').Append(string.Concat(head.Select(_ => "---|"))).AppendLine();
        int count = 0;
        foreach (string[] row in rows)
        {
            sb.Append("| ").Append(string.Join(" | ", row.Select(Cell))).AppendLine(" |");
            count++;
        }
        if (count == 0) sb.Append("| (없음)").Append(string.Concat(Enumerable.Repeat(" |", head.Length))).AppendLine();
        sb.AppendLine();
    }

    private static string Cell(string value)
    {
        return string.IsNullOrEmpty(value) ? "" : value.Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");
    }

    private static string Code(string value)
    {
        return string.IsNullOrEmpty(value) ? "" : "`" + value + "`";
    }

    private static string Short(IEnumerable<string> items, int max = MaxListed)
    {
        List<string> list = items.ToList();
        if (list.Count == 0) return "";
        string head = string.Join(", ", list.Take(max));
        return list.Count > max ? $"{head} 외 {list.Count - max}개" : head;
    }

    private static string Join(string separator, params string[] parts)
    {
        return string.Join(separator, parts.Where(p => !string.IsNullOrEmpty(p)));
    }

    private static string MB(long bytes)
    {
        return bytes >= 1024 * 1024
            ? (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB"
            : (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
    }
}
