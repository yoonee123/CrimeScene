# -*- coding: utf-8 -*-
# 하네스 사용 설명서 PDF 생성기. 실행: python Docs/Harness/make_harness_howto_pdf.py (reportlab, 맑은 고딕 필요)
# "규칙이 무엇인가"는 Harness_Overview PDF·Harness_Guide.md·Harness_Thin.md 가 말한다. 이 문서는 "내가 무엇을 하면 되는가"만 상황별로 적는다.
# 절차가 바뀌면 이 파일의 표를 고치고 다시 뽑는다. 출력은 같은 폴더의 Harness_HowTo_<날짜>.pdf
import os
from reportlab.lib.pagesizes import A4
from reportlab.lib import colors
from reportlab.lib.units import mm
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont

pdfmetrics.registerFont(TTFont('Malgun', 'C:/Windows/Fonts/malgun.ttf'))
pdfmetrics.registerFont(TTFont('MalgunB', 'C:/Windows/Fonts/malgunbd.ttf'))
pdfmetrics.registerFontFamily('Malgun', normal='Malgun', bold='MalgunB', italic='Malgun', boldItalic='MalgunB')

NAVY = colors.HexColor('#1F3A5F'); GRAY = colors.HexColor('#F2F4F7'); LINE = colors.HexColor('#C9CED6')
BLUE = colors.HexColor('#DCE8F5'); GREEN = colors.HexColor('#E3F1E4'); AMBER = colors.HexColor('#FBEFD9'); RED = colors.HexColor('#F9E0E0')

base = ParagraphStyle('base', fontName='Malgun', fontSize=8.8, leading=12.6)
h1 = ParagraphStyle('h1', parent=base, fontName='MalgunB', fontSize=17, leading=22, textColor=NAVY, spaceAfter=2)
h2 = ParagraphStyle('h2', parent=base, fontName='MalgunB', fontSize=11.5, leading=15, textColor=NAVY, spaceBefore=10, spaceAfter=4, keepWithNext=1)
sub = ParagraphStyle('sub', parent=base, textColor=colors.HexColor('#555555'), fontSize=8.6)
body = ParagraphStyle('body', parent=base, spaceAfter=3)
cell = ParagraphStyle('cell', parent=base, fontSize=8, leading=10.8)
cellb = ParagraphStyle('cellb', parent=cell, fontName='MalgunB')
note = ParagraphStyle('note', parent=base, fontSize=8, leading=10.8, textColor=colors.HexColor('#444444'), leftIndent=4, spaceBefore=3)
say = ParagraphStyle('say', parent=cell, textColor=NAVY, fontName='MalgunB')


def P(t, st=cell):
    return Paragraph(t, st)


def table(rows, widths, fills=None, first_col_style=None):
    data = []
    for i, r in enumerate(rows):
        row = []
        for j, c in enumerate(r):
            if i == 0:
                row.append(P(c, cellb))
            elif j == 0 and first_col_style is not None:
                row.append(P(c, first_col_style))
            else:
                row.append(P(c))
        data.append(row)
    t = Table(data, colWidths=widths, repeatRows=1)
    st = [('GRID', (0, 0), (-1, -1), 0.4, LINE), ('VALIGN', (0, 0), (-1, -1), 'TOP'),
          ('LEFTPADDING', (0, 0), (-1, -1), 4), ('RIGHTPADDING', (0, 0), (-1, -1), 4),
          ('TOPPADDING', (0, 0), (-1, -1), 2.5), ('BOTTOMPADDING', (0, 0), (-1, -1), 2.5),
          ('BACKGROUND', (0, 0), (-1, 0), GRAY)]
    for i in range(1, len(rows)):
        if i % 2 == 0:
            st.append(('BACKGROUND', (0, i), (-1, i), colors.HexColor('#FAFBFC')))
    if fills:
        for (r, c, col) in fills:
            st.append(('BACKGROUND', (c, r), (c, r), col))
    t.setStyle(TableStyle(st))
    return t


def footer(c, doc):
    c.saveState()
    c.setFont('Malgun', 7)
    c.setFillColor(colors.HexColor('#777777'))
    c.drawString(15 * mm, 8 * mm, '세션 하네스 사용 설명서 · 규칙은 Harness_Overview PDF / Harness_Guide.md / Harness_Thin.md · 2026-09-17')
    c.drawRightString(A4[0] - 15 * mm, 8 * mm, str(doc.page))
    c.restoreState()


out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Harness_HowTo_2026-09-17.pdf')
doc = SimpleDocTemplate(out, pagesize=A4, leftMargin=15 * mm, rightMargin=15 * mm, topMargin=12 * mm, bottomMargin=14 * mm,
                        title='세션 하네스 사용 설명서', author='CrimeScene 브레인 세션')
W = 180 * mm
s = []
s.append(Paragraph('세션 하네스 사용 설명서', h1))
s.append(Paragraph('내가 무엇을 하면 되는가 — 라운드 하나를 돌리는 법, 프롬프트에 붙는 줄 읽는 법, 막혔을 때, 새 PC·새 프로젝트에 적용하는 법', sub))
s.append(Spacer(1, 3))
s.append(Paragraph('규칙 자체는 <b>규약 한눈에 보기(Harness_Overview PDF)</b>에 있다. 이 문서는 그 규칙 아래에서 <b>사용자가 실제로 하는 일</b>만 순서대로 적는다. 사용자가 하는 일은 크게 넷이다 — 브레인에게 말하기, 칩 누르기, 머지 승인하기, Claude 가 못 하는 몇 가지를 직접 하기.', body))

# ------------------------------------------------------------------ 1
s.append(Paragraph('1. 라운드 하나를 돌리는 법', h2))
s.append(table([
    ['단계', '내가 하는 일', 'Claude 가 하는 일', '끝났다는 신호'],
    ['① 브레인 열기', '새 세션을 열고 첫 메시지를 <b>[브레인]</b> 으로 시작한다. 이어받을 때는 "Docs/Handoff/&lt;최신 인계서&gt; 를 읽고 이어받아" 를 붙인다', '인계서·보드·PR 상태를 읽고 현재 위치를 보고', '브레인이 "어디까지 됐고 다음은 무엇"을 말한다'],
    ['② 요구 말하기', '만들고 싶은 것을 말한다. 브레인이 묻는 "확인 필요" 항목에 답한다. 확정 전에는 코드가 나오지 않는 것이 정상', '명세 작성(Docs/Specs, 머리에 작업 id·의존), 문서 PR 머지', '명세 PR 번호와 "S2 칩을 띄웠다"'],
    ['③ 구현', '화면에 뜬 <b>칩을 누른다</b>. 병렬 칩이 여러 개면 전부 눌러도 된다(의존이 있으면 훅이 막는다)', 'S2 세션이 start → 구현 → 보고서 → IMPLEMENTED', '프롬프트 보드에 IMPLEMENTED. 세션이 요약을 브레인에 보낸다'],
    ['④ 검증', '브레인에 "S3 칩 띄워"(미리 "S2 끝나면 바로 S3 띄워" 라고 해 두면 알아서 한다). 칩을 누른다', 'S3 가 테스트·리뷰 → 보고서 PR → VERIFIED. 브레인이 판정(채택·조건부·불채택)', '브레인의 판정 문장'],
    ['⑤ 통합', '<b>씬·인스펙터 작업이 있으면 메인 트리에서 [통합] 세션을 직접 연다</b>(에디터 필요). 문서·서버·홈 파일뿐이면 통합 칩을 누른다', '통합 지시서대로 적용, Play Mode·콘솔 확인, 브랜치 커밋, PR, 검증 결과 보고', '"머지해도 되는지" 묻는 보고'],
    ['⑥ 머지', '채팅에 <b>"머지"</b>. 단, 씬·팀원 폴더·Packages·ProjectSettings 가 섞인 PR 과 팀원 PR 은 <b>내가 에디터에서 확인하고 직접 머지</b>', '내 담당 범위 PR 만 머지, INTEGRATED, Jira 전달, 워크트리·브랜치 정리', '통합 보고서(문서 영향·정리 결과 포함)'],
    ['⑦ 마감', '브레인에 "통합 결과 오면 DONE 판정하고 마무리해"', 'DONE, Jira 완료, 문서 영향 반영, 다음 라운드 제안', '보드에 DONE'],
    ['⑧ 세션 닫기', '"확정된 최종 사안만 요약해 줘" → 인계서가 생기면 "끝난 세션 다 보관해"', '인계서 작성(Docs/Handoff), 끝난 세션 보관, 빈 폴더 삭제', '인계서 PR 번호'],
], [20 * mm, 62 * mm, 58 * mm, 40 * mm], fills=[(1, 0, AMBER), (2, 0, AMBER), (3, 0, BLUE), (4, 0, GREEN), (5, 0, BLUE), (6, 0, BLUE), (7, 0, AMBER), (8, 0, AMBER)]))
s.append(Paragraph('<b>한 세션 = 한 목적.</b> 브레인에게 구현을 시키지 않고, S2 에게 판정을 시키지 않는다. 다른 역할의 일을 요청하면 세션이 "브레인에 넘긴다 / 통합 세션에 넘긴다" 고 답하는 것이 정상이다. 세션끼리는 메시지로 결과를 주고받으므로 내가 복사해 나를 필요는 거의 없다. 상대 세션 창에 <b>승인 대기 메시지</b>가 떠 있으면 승인해 준다.', note))

# ------------------------------------------------------------------ 2
s.append(Paragraph('2. 프롬프트에 붙는 두 줄 읽는 법', h2))
s.append(table([
    ['붙는 줄 (예)', '뜻', '할 일'],
    ['[task] RUNNING: UNITY-222(S2) · READY: UNITY-221 · WAITING: UNITY-220 ← UNITY-219', '작업 보드. RUNNING 은 누가 작업 중, READY 는 지금 시작할 수 있음, WAITING 은 화살표 오른쪽 작업이 DONE 이 되기를 기다림', 'READY 가 있으면 브레인에 "UNITY-221 S2 칩 띄워". WAITING 은 기다린다'],
    ['[task] IMPLEMENTED: … / VERIFIED: … / INTEGRATED: …', '구현 끝(검증 대기) / 검증 통과(통합 대기) / 통합 끝(브레인 마감 대기)', '각각 S3 칩, 통합, "DONE 판정해" 차례'],
    ['[task] DONE: 2', '저장된 작업이 전부 끝났다', '없음'],
    ['[task] DEPENDENCY_CYCLE A → B → A — 모든 작업 차단', '명세의 의존이 서로를 가리킨다. 어떤 작업도 시작되지 않는다', '브레인에 "의존 순환 풀어 줘"'],
    ['[task] WARN 파일:줄 unparsed front matter line', '명세 머리의 그 줄을 읽지 못했다. 의존이 빠져 있을 수 있다', '브레인에 "그 명세 front matter 고쳐 줘"'],
    ['[guard] 저장소 메인 트리 … 가 … 브랜치에 있다', '메인 트리가 main 이 아니다(통합 중이거나 내가 GitHub Desktop 으로 옮김)', '통합 세션이 쓰는 중이면 <b>메인 트리에서 커밋하지 않는다</b>(Desktop 포함). 내가 옮긴 것이면 볼일이 끝난 뒤 main 으로 되돌린다'],
], [62 * mm, 66 * mm, 52 * mm]))
s.append(Paragraph('보드를 직접 보고 싶으면 아무 세션에나 "작업 보드 보여 줘" 라고 하면 된다(<b>task_guard.py status</b>). 상태는 저장소의 .git 폴더 안에 있어서 GitHub Desktop 으로 브랜치를 바꿔도 사라지지 않는다.', note))

# ------------------------------------------------------------------ 3
s.append(Paragraph('3. 자주 쓰는 말 한마디', h2))
s.append(table([
    ['이렇게 말한다', '언제'],
    ['[브레인] Docs/Handoff/&lt;최신&gt; 를 읽고 이어받아', '브레인 세션을 새로 열 때'],
    ['S2 끝나면 바로 S3 칩 띄우고, 통합까지 진행해', '단계마다 기다렸다 말하기 싫을 때. 브레인이 알림을 걸고 순서대로 진행한다(칩 누르기와 머지 승인은 여전히 내 몫)'],
    ['머지', '통합 세션이 검증 결과를 보고한 뒤. 승인은 PR 하나에 한 번'],
    ['그래서 지금 어디까지 됐어?', '아무 때나. 브레인이 보드·PR·남은 일을 정리한다'],
    ['확정된 최종 사안만 요약해 줘', '대화가 길어졌을 때, 세션을 닫기 전에'],
    ['끝난 세션 다 보관하고 정리해', '라운드가 끝난 뒤. 보관은 되돌릴 수 있다'],
    ['그건 하지 마 / 되돌려', '세션이 역할 밖 일을 하려 할 때. 규약이 기계보다 우선이다'],
], [92 * mm, 88 * mm], first_col_style=say))

# ------------------------------------------------------------------ 4
s.append(Paragraph('4. 내가 직접 해야 하는 것 — Claude 가 못 하거나 하면 안 되는 일', h2))
s.append(table([
    ['일', '왜', '방법'],
    ['씬·프리팹·팀원 폴더·Packages·ProjectSettings·.claude·.gitignore 가 섞인 PR 머지, 팀원이 올린 PR 머지', '훅 G-merge 가 Claude 의 머지를 막는다. 에디터에서 봐야 하는 변경이다', '에디터에서 확인 → 터미널에서 머지(5절 명령) 또는 GitHub 웹'],
    ['훅 파일(~/.claude/hooks/*.py) 설치·교체', '등록된 훅은 분류기(Self-Modification)가 Claude 의 쓰기를 막는다', 'S3 가 통과시킨 사본을 세션이 알려 준 경로에서 홈 hooks 폴더로 복사'],
    ['분류기가 막은 그 밖의 일 (예: Merge Without Review)', '세션은 우회하지 않고 명령을 넘겨준다', '넘겨받은 명령을 그대로 실행'],
    ['안 지워지는 빈 워크트리 폴더', '그 폴더를 작업 폴더로 잡은 세션이 열려 있다', '"끝난 세션 보관해" → 그 뒤 폴더 삭제(브레인에게 시켜도 된다)'],
    ['통합 중 메인 트리에서 커밋하지 않기', '그 사이의 커밋은 머지에서 빠져 고아가 된다(2026-09-14 실제 발생)', '손댈 일이 있으면 통합 세션에 말한다'],
    ['원격 잔여 브랜치 삭제, 개인 저장소 푸시 시점', '되돌리기 어려운 판단이라 세션이 하지 않는다', 'GitHub 웹 또는 터미널'],
], [58 * mm, 60 * mm, 62 * mm]))

# ------------------------------------------------------------------ 5
s.append(Paragraph('5. 막혔을 때 — 보이는 문장, 뜻, 할 일', h2))
s.append(table([
    ['보이는 문장', '뜻', '할 일'],
    ['File is in a directory that is denied by your permission settings / Permission to use Bash … has been denied', 'permissions.deny 에 걸렸다(씬·프리팹·meta, 팀원 폴더, .env, 파괴적 git)', '정상이다. 그 파일은 에디터나 담당자가 고친다'],
    ['차단(G-main): main 브랜치에서 git commit …', '기본 브랜치에 직접 커밋·푸시하려 했다. 세션의 작업 폴더가 메인 트리(main)일 때는 문자열 안의 명령도 걸린다', '세션이 작업 브랜치·문서 워크트리로 옮겨서 다시 한다. 내가 할 일은 없다'],
    ['차단(G-merge): PR N 은 Claude 가 머지하지 않는 경로를 바꾼다', '씬·팀원 폴더·설정이 섞인 PR', '4절 첫 줄 — 내가 확인하고 직접 머지'],
    ['차단(G-task): PR N 는 X 의 통합인데 상태가 … 다', '검증(VERIFIED) 전 작업을 머지하려 했다', 'S3 검증을 먼저 돌린다'],
    ['BLOCKED … cannot start. Waiting for: - X : VERIFIED', '선행 작업 X 가 아직 DONE 이 아니다', 'X 라운드를 마감(DONE)한 뒤 다시 시작'],
    ['DENY … Expected state: IMPLEMENTED', '역할이 건너뛸 수 없는 상태를 건너뛰려 했다(예: S3 가 구현 중인 작업을 검증)', '기대 상태를 만드는 역할의 차례를 먼저 끝낸다'],
    ['DENY … state file is corrupt: 경로', '상태 파일이 깨졌다(아주 드묾). 그동안 보드도 안 나온다', '그 파일을 지우고 브레인에 "보고서 근거로 상태 다시 세워 줘"'],
    ['git worktree remove … 실패 / Device or resource busy', '미추적 파일이 남았거나 다른 세션이 그 폴더를 잡고 있다', '통합 세션이 폐기 파일을 먼저 지운다. 잠긴 폴더는 세션 보관 뒤 삭제'],
    ['세션이 아무 말 없이 멈춤', '다른 세션의 메시지가 승인 대기 중이거나 권한 확인 창이 떠 있다', '그 세션 창을 열어 승인'],
    ['훅이 아무것도 안 막는다', 'python 이 없거나 저장소에 .claude/guard.json 이 없다. 훅은 고장 나면 열린다', '6절의 설치 목록 확인'],
], [62 * mm, 66 * mm, 52 * mm], fills=[(2, 0, RED), (3, 0, RED), (4, 0, RED), (5, 0, AMBER), (6, 0, AMBER), (7, 0, AMBER)]))
s.append(Paragraph('직접 머지할 때의 한 줄(숫자는 PR 번호): <b>gh pr merge 123 --merge --delete-branch --admin</b> — --admin 은 보호를 끄는 것이 아니라 룰셋 때문에 gh 가 멈추는 것을 풀어 주는 플래그다.', note))

# ------------------------------------------------------------------ 6
s.append(Paragraph('6. 새 PC · 새 프로젝트에 적용하기', h2))
s.append(table([
    ['어디', '있어야 하는 것', '확인'],
    ['사용자 홈 ~/.claude/ (PC 마다 한 번)', 'CLAUDE.md(규약) · settings.json 의 permissions.deny 21줄과 hooks 등록 4줄 · hooks/git_guard.py, hooks/task_guard.py · python 3', 'python ~/.claude/hooks/task_guard.py status 가 오류 없이 끝난다. 테스트: python -m unittest discover -s ~/.claude/hooks/tests'],
    ['저장소 (프로젝트마다)', '.claude/guard.json(기본 브랜치, 머지 금지 경로) · .claude/settings.json(프로젝트 deny) · CLAUDE.md(담당 폴더·편집 경로·머지 범위·문서 지도) · Docs/Specs, Integration, Reviews, Handoff, Harness 폴더', '새 세션 첫 프롬프트에 [guard]·[task] 줄이 필요할 때 붙는다. 씬 파일 Edit 가 거부된다'],
    ['main 에 직접 커밋하는 개인 저장소', '<b>guard.json 을 두지 않는다</b>(두면 모든 커밋이 막힌다). deny 만 둔다 — Portfolio 가 이 구성이다', '커밋이 막히지 않는다'],
    ['설정을 바꾼 뒤', '설정은 새 세션부터 적용된다. 열려 있던 세션은 새로 연다', '—'],
], [44 * mm, 86 * mm, 50 * mm]))
s.append(Paragraph('홈 폴더는 버전 관리 밖이다. 새 PC 로 옮길 때는 ~/.claude 의 CLAUDE.md · settings.json · hooks 폴더를 통째로 복사한다. 훅을 고칠 때는 세션이 사본에서 만들고 S3 가 검증한 뒤 <b>내가 복사해 설치</b>한다(4절).', note))

# ------------------------------------------------------------------ 7
s.append(Paragraph('7. 더 읽을 것', h2))
s.append(table([
    ['알고 싶은 것', '문서'],
    ['규칙 전체를 한눈에 (역할·7단계·Git·안전장치)', 'Docs/Harness/Harness_Overview_2026-09-17.pdf'],
    ['세션이 읽는 요약과 명령 치트시트 (front matter 쓰는 법, task_guard 명령)', 'Docs/Harness/Harness_Guide.md 8·9장'],
    ['왜 이렇게 설계했나, 무엇을 막고 무엇을 못 막나, 훅을 고치는 절차', 'Docs/Harness/Harness_Thin.md 1·4·5·8장'],
    ['규약 정본 / 이 프로젝트의 값', '~/.claude/CLAUDE.md / 저장소 CLAUDE.md'],
    ['지금 상태와 다음 할 일', 'Docs/Handoff/ 의 가장 최근 인계서'],
], [92 * mm, 88 * mm]))

doc.build(s, onFirstPage=footer, onLaterPages=footer)
print('written', out)
