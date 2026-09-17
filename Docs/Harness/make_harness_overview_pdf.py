# -*- coding: utf-8 -*-
# 하네스 규약 한눈에 보기 PDF 생성기. 실행: python Docs/Harness/make_harness_overview_pdf.py (reportlab, 맑은 고딕 필요)
# 규약이 바뀌면 이 파일의 표 내용을 고치고 다시 뽑는다. 출력은 같은 폴더의 Harness_Overview_<날짜>.pdf
import math
from reportlab.lib.pagesizes import A4
from reportlab.lib import colors
from reportlab.lib.units import mm
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.graphics.shapes import Drawing, Rect, String, Line, Polygon

pdfmetrics.registerFont(TTFont('Malgun', 'C:/Windows/Fonts/malgun.ttf'))
pdfmetrics.registerFont(TTFont('MalgunB', 'C:/Windows/Fonts/malgunbd.ttf'))
pdfmetrics.registerFontFamily('Malgun', normal='Malgun', bold='MalgunB', italic='Malgun', boldItalic='MalgunB')

NAVY = colors.HexColor('#1F3A5F'); GRAY = colors.HexColor('#F2F4F7'); LINE = colors.HexColor('#C9CED6')
BLUE = colors.HexColor('#DCE8F5'); GREEN = colors.HexColor('#E3F1E4'); AMBER = colors.HexColor('#FBEFD9'); RED = colors.HexColor('#F9E0E0')

base = ParagraphStyle('base', fontName='Malgun', fontSize=8.6, leading=12)
small = ParagraphStyle('small', parent=base, fontSize=7.4, leading=9.8)
h1 = ParagraphStyle('h1', parent=base, fontName='MalgunB', fontSize=17, leading=22, textColor=NAVY, spaceAfter=2)
h2 = ParagraphStyle('h2', parent=base, fontName='MalgunB', fontSize=11, leading=14, textColor=NAVY, spaceBefore=7, spaceAfter=3, keepWithNext=1)
sub = ParagraphStyle('sub', parent=base, textColor=colors.HexColor('#555555'), fontSize=8.4)
cell = ParagraphStyle('cell', parent=base, fontSize=7.5, leading=9.7)
cellb = ParagraphStyle('cellb', parent=cell, fontName='MalgunB')
note = ParagraphStyle('note', parent=small, textColor=colors.HexColor('#444444'), leftIndent=4, spaceBefore=3)


def P(t, st=cell):
    return Paragraph(t, st)


def table(rows, widths, header=True, fills=None):
    data = []
    for i, r in enumerate(rows):
        data.append([P(c, cellb) if (header and i == 0) else P(c) for c in r])
    t = Table(data, colWidths=widths, repeatRows=1 if header else 0)
    st = [('GRID', (0, 0), (-1, -1), 0.4, LINE), ('VALIGN', (0, 0), (-1, -1), 'TOP'),
          ('LEFTPADDING', (0, 0), (-1, -1), 4), ('RIGHTPADDING', (0, 0), (-1, -1), 4),
          ('TOPPADDING', (0, 0), (-1, -1), 2), ('BOTTOMPADDING', (0, 0), (-1, -1), 2)]
    if header:
        st.append(('BACKGROUND', (0, 0), (-1, 0), GRAY))
    for i in range(1 if header else 0, len(rows)):
        if i % 2 == 0:
            st.append(('BACKGROUND', (0, i), (-1, i), colors.HexColor('#FAFBFC')))
    if fills:
        for (r, c, col) in fills:
            st.append(('BACKGROUND', (c, r), (c, r), col))
    t.setStyle(TableStyle(st))
    return t


def flow():
    W, H = 175 * mm, 68 * mm
    d = Drawing(W, H)

    def box(x, y, w, h, text, fill=BLUE, bold=False, size=8):
        d.add(Rect(x, y, w, h, fillColor=fill, strokeColor=NAVY, strokeWidth=0.8, rx=3, ry=3))
        lines = text.split('\n')
        lh = size + 2.5
        ty = y + h / 2 + (len(lines) - 1) * lh / 2 - size * 0.35
        for i, ln in enumerate(lines):
            d.add(String(x + w / 2, ty - i * lh, ln, fontName='MalgunB' if (bold and i == 0) else 'Malgun',
                         fontSize=size, textAnchor='middle', fillColor=NAVY))

    def arrow(x1, y1, x2, y2):
        d.add(Line(x1, y1, x2, y2, strokeColor=NAVY, strokeWidth=0.9))
        a = math.atan2(y2 - y1, x2 - x1)
        s = 4
        d.add(Polygon([x2, y2, x2 - s * math.cos(a - 0.5), y2 - s * math.sin(a - 0.5),
                       x2 - s * math.cos(a + 0.5), y2 - s * math.sin(a + 0.5)], fillColor=NAVY, strokeColor=NAVY))

    bw, bh = 34 * mm, 18 * mm
    box(2 * mm, 44 * mm, bw, bh, '브레인\n기획·명세·판정\n(산출물은 문서뿐)', fill=AMBER, bold=True)
    box(48 * mm, 54 * mm, 30 * mm, 10 * mm, 'S2 모듈 A (워크트리)', size=7.5)
    box(48 * mm, 41 * mm, 30 * mm, 10 * mm, 'S2 모듈 B (워크트리)', size=7.5)
    box(48 * mm, 28 * mm, 30 * mm, 10 * mm, 'S3 검증 (보고서만)', fill=GREEN, size=7.5)
    arrow(36 * mm, 55 * mm, 48 * mm, 59 * mm)
    arrow(36 * mm, 53 * mm, 48 * mm, 46 * mm)
    arrow(36 * mm, 51 * mm, 48 * mm, 33 * mm)
    arrow(63 * mm, 54 * mm, 63 * mm, 51 * mm)
    arrow(63 * mm, 41 * mm, 63 * mm, 38 * mm)
    box(92 * mm, 39 * mm, bw, bh, '통합 (메인 트리)\n에디터·씬 연결·Play Mode\n브랜치 커밋 → PR', fill=BLUE, bold=True)
    arrow(78 * mm, 33 * mm, 92 * mm, 48 * mm)
    box(134 * mm, 39 * mm, 39 * mm, bh, '머지 뒤 (통합)\n5 Jira  6 문서 영향\n7 워크트리·브랜치 정리', fill=GRAY, bold=True)
    arrow(126 * mm, 48 * mm, 134 * mm, 48 * mm)
    g = colors.HexColor('#555555')
    d.add(String(2 * mm, 20 * mm, 'S2·S3 입력: Docs/Specs/*.md (확정 명세만, 대화는 넘기지 않는다)', fontName='Malgun', fontSize=7, fillColor=g))
    d.add(String(2 * mm, 14.5 * mm, '통합 입력: Docs/Integration/*.md ("- 대상 브랜치:" 줄 필수)', fontName='Malgun', fontSize=7, fillColor=g))
    d.add(String(2 * mm, 9 * mm, '검증 없이 통합하지 않는다. 판정·범위·규칙 변경·세션 배포는 브레인만.', fontName='MalgunB', fontSize=7, fillColor=NAVY))
    d.add(String(2 * mm, 3 * mm, '보고서: Docs/Reviews/<날짜>_<주제>.md   머지: docs/* 는 즉시, 담당 PR 은 채팅 "머지" 승인 뒤 gh pr merge --admin', fontName='Malgun', fontSize=7, fillColor=g))
    return d


def footer(c, doc):
    c.saveState()
    c.setFont('Malgun', 7)
    c.setFillColor(colors.HexColor('#777777'))
    c.drawString(15 * mm, 8 * mm, '세션 하네스 규약 한눈에 보기 · 정본 ~/.claude/CLAUDE.md, CrimeScene Docs/Harness/Harness_Thin.md · 2026-09-17')
    c.drawRightString(A4[0] - 15 * mm, 8 * mm, str(doc.page))
    c.restoreState()


import os
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Harness_Overview_2026-09-17.pdf')
doc = SimpleDocTemplate(out, pagesize=A4, leftMargin=15 * mm, rightMargin=15 * mm, topMargin=11 * mm, bottomMargin=13 * mm,
                        title='세션 하네스 규약 한눈에 보기', author='CrimeScene 브레인 세션')
s = []
s.append(Paragraph('세션 하네스 규약 한눈에 보기', h1))
s.append(Paragraph('Claude Code 를 세션 단위로 다루는 규칙 · 얇은 하네스(2026-09-17) 기준 · 규칙은 사용자 홈에, 값은 저장소에, 사실은 Docs 에', sub))
s.append(Spacer(1, 4))

s.append(Paragraph('1. 한 문장 원칙과 세 층', h2))
s.append(table([
    ['층', '어디', '무엇', '언제 고치나'],
    ['규칙', '<b>~/.claude/CLAUDE.md</b>', '역할 4종, 워크플로 7단계, Git·PR, 안전장치. 프로젝트 이름이 나오지 않는다', '일하는 방식이 바뀔 때'],
    ['값', '<b>&lt;저장소&gt;/CLAUDE.md</b>', '담당 폴더, 역할별 편집 경로, 머지 범위, 문서 지도', '팀·경로가 바뀔 때'],
    ['사실', '<b>Docs/</b>', '기획·기술 정본(번호 문서, Specs), 시점 기록(Integration, Reviews), 인계(Handoff)', '코드가 바뀔 때'],
], [14 * mm, 36 * mm, 92 * mm, 33 * mm]))
s.append(Paragraph('<b>한 세션 = 한 목적.</b> 세션 간에는 대화가 아니라 확정된 명세만 넘긴다. 규약은 저장소에 <b>.claude/guard.json</b> 이 있을 때만 적용된다.', note))

s.append(Paragraph('2. 세션 4종 — 첫 메시지 접두어로 역할을 선언한다', h2))
s.append(table([
    ['접두어', '역할', '편집 가능', 'git', '하지 않는 것'],
    ['<b>[브레인]</b>', '기획·명세·세션 배포·판정. 오케스트레이션만', 'Docs/, CLAUDE.md', '자기 문서 워크트리에서만 커밋·PR. docs/* PR 은 바로 머지', '코드·씬·프리팹 편집, 코드 브랜치 병합·충돌 해결·커밋'],
    ['<b>[S2 &lt;모듈&gt;]</b>', '확정 명세 범위 안에서 모듈 하나 구현', 'Assets/Jeong/, Server/, Docs/Reviews/', '자기 claude/* 워크트리 브랜치', '다른 모듈, 씬·프리팹(인스펙터 연결은 보고서에)'],
    ['<b>[S3 검증]</b>', '컴파일·리뷰·QA·콘솔 분석', 'Docs/Reviews/', '없음(보고서는 브레인이 회수)', '기능 구현, 코드 수정, 채택 판단'],
    ['<b>[통합]</b>', '검증된 결과를 메인 트리에 적용, 씬 연결, Play Mode, 커밋·PR·머지, Jira·문서 영향·정리', '통합 명세의 "편집 허용 파일" 목록', '<b>메인 트리에서 git 을 조작하는 유일한 세션</b>', '명세 없는 통합, 검증 생략, 규칙 변경'],
], [22 * mm, 46 * mm, 36 * mm, 38 * mm, 33 * mm], fills=[(1, 0, AMBER), (2, 0, BLUE), (3, 0, GREEN), (4, 0, GRAY)]))
s.append(Paragraph('<b>결정 경계:</b> 채택·불채택, 검증 생략, 규칙 변경, 다음 라운드 범위, 칩(세션) 배포는 <b>브레인만</b>. 다른 세션이 이런 요청을 받으면 "브레인에 넘긴다"고 답하고 실행하지 않는다. 역할을 바꾸려면 새 세션을 연다.', note))

s.append(Paragraph('3. 라운드 흐름 (병렬 세션과 7단계)', h2))
s.append(flow())
s.append(table([
    ['단계', '세션', '할 일', '산출물'],
    ['1 스펙 확정', '브레인', '요구사항·인터페이스 확정, 세션 간 접점을 먼저 명세에 적는다', 'Docs/Specs/&lt;모듈&gt;.md'],
    ['2 구현', 'S2', '명세 범위 안에서 구현 (워크트리, 에디터 없음)', '워크트리 코드 + 인스펙터 연결 메모'],
    ['3 검증', 'S3', '컴파일(배치모드), 리뷰, 규격 준수. 조건부 판정 가능', 'Docs/Reviews/*.md'],
    ['4 통합', '통합', '메인 트리 적용, 씬 연결, 콘솔·Play Mode, 브랜치 커밋 → PR → 승인 뒤 머지', '머지된 PR'],
    ['5 Jira', '통합 → Jira 세션', '머지 직후 PR 번호·상태 바뀔 이슈·근거 보고서를 전달', '갱신된 이슈 키'],
    ['6 문서 반영', '통합 → 브레인', '보고서 끝 "## 문서 영향": 사실이 달라진 문서를 한 줄씩. 브레인이 갱신', '갱신된 정본 문서'],
    ['7 정리', '통합', '그 라운드의 워크트리·머지된 브랜치 삭제. 미커밋 파일이 있으면 지우지 않고 보고', '정리 결과 (보고서 끝)'],
], [22 * mm, 26 * mm, 90 * mm, 37 * mm]))
s.append(Paragraph('<b>작업 상태:</b> 1 → READY(의존에서 파생) · 2 시작 → RUNNING · 2 완료 → IMPLEMENTED · 3 통과 → VERIFIED · 4 착수 → INTEGRATION_READY · 4 머지 → INTEGRATED · 5~7 뒤 → DONE. S2 는 IMPLEMENTED 까지, S3 는 VERIFIED 만, 통합은 INTEGRATED 까지, <b>DONE 은 브레인만</b>. 시작 조건은 명세 front matter 의 depends_on 전원 DONE, 통합 착수는 같은 integration_group 전원 VERIFIED. 상태 정본은 저장소 .git/task_state.json, 명령은 task_guard.py 의 status · start · set · reset.', note))

s.append(Paragraph('4. Git · PR 규칙', h2))
s.append(table([
    ['항목', '규칙'],
    ['브랜치', 'feat/ fix/ refactor/ docs/ &lt;주제&gt;. 기본 브랜치에 직접 커밋하지 않는다(통합 세션도). 워크트리 칩의 claude/* 는 통합 뒤 정리'],
    ['커밋 첫 줄', '[Feat] / [Fix] / [Refactor] / [Docs] / [Design] 한글 요약. 본문에 파일별 요약과 검증 방법'],
    ['PR', 'gh pr create --base main. 본문은 템플릿: _날짜_ → ## 주요 변경 사항 → ## 테스트 방법 → ## 주의 사항 및 참고. git diff --stat origin/main 범위를 적는다'],
    ['머지 절차', '통합 세션이 검증 결과(테스트 수, Play Mode, 콘솔 에러 수, diff 범위) 보고 → 사용자가 채팅에서 "머지" → gh pr merge &lt;n&gt; --merge --delete-branch --admin. 승인은 PR 하나에 한 번'],
    ['Claude 머지 범위', 'Assets/Jeong/, Server/, Docs/, CLAUDE.md 만 바꾸는 PR. docs/* 는 승인 없이 즉시. 팀원 폴더·Assets/Main·Packages·ProjectSettings 가 섞인 PR 과 팀원 PR 은 사용자가 직접'],
    ['--admin 이유', '룰셋 Restrict updates 때문에 모든 머지가 소유자 우회로 처리되고 GitHub 이 BLOCKED 로 표시해 gh 가 멈춘다. 보호를 끄는 게 아니다'],
    ['머지 뒤', '메인 트리는 통합 세션이 git pull --ff-only. 통합 중(메인 트리가 다른 브랜치)에는 사용자도 메인 트리에서 커밋하지 않는다(GitHub Desktop 포함)'],
], [30 * mm, 145 * mm]))

s.append(Paragraph('5. 안전장치 — 되돌릴 수 없는 사고만 기계가 막고, 역할 경계는 규약', h2))
s.append(table([
    ['수단', '무엇을 막나', '어디에'],
    ['<b>permissions.deny (홈)</b>', 'push --force · reset --hard · clean -f · rm -rf, 맨 git stash, .env·.pem·.ppk 읽기, .unity·.prefab·.meta 텍스트 편집(&gt; 리다이렉트 포함)', '~/.claude/settings.json — 모든 프로젝트'],
    ['<b>permissions.deny (저장소)</b>', '팀원 폴더(Jiho·Sleepyeon·Yeonju), Assets/Main, Packages, ProjectSettings, UserSettings 텍스트 편집', '&lt;저장소&gt;/.claude/settings.json'],
    ['<b>훅 git_guard.py</b>', 'G-main: 기본 브랜치에서 git commit·push, push … main / G-merge: gh pr merge 대상 PR 이 merge_deny 경로를 바꾸면 / N-tree: 메인 트리가 다른 브랜치면 안내만', '~/.claude/hooks/ + &lt;저장소&gt;/.claude/guard.json 이 있을 때만'],
    ['<b>훅 task_guard.py</b>', '의존 미충족 작업의 시작, 역할 밖 상태 전이(S2 의 DONE 등), 순환 의존, RUNNING 중복 시작 / G-task: 검증(VERIFIED) 전 작업의 PR 머지 / 프롬프트마다 작업 보드 한 줄', '~/.claude/hooks/ + 명세 front matter + .git/task_state.json'],
    ['<b>규약 (칩 첫 줄 · 결정 경계)</b>', '역할 밖 편집, 브레인의 코드 편집, S3 의 커밋, 명세 없는 통합, 검증 생략, 브레인 외 칩 배포, 승인 없는 머지', '~/.claude/CLAUDE.md 2·5장, 칩 프롬프트 첫 줄'],
], [36 * mm, 94 * mm, 45 * mm], fills=[(1, 0, RED), (2, 0, RED), (3, 0, AMBER), (4, 0, AMBER), (5, 0, GREEN)]))
s.append(Paragraph('<b>알고 받아들이는 구멍:</b> Bash 규칙은 명령 문자열 매칭이라 sh -c · git -C · cd &lt;다른 저장소&gt; &amp;&amp; git 은 못 막는다(실수 방지선이지 보안 경계가 아니다). sed -i · cp 로 씬 덮어쓰기도 못 막는다. 훅이 고장 나면 열린다(python 없는 PC 는 훅 항목 동작 안 함). 설정은 <b>새 세션부터</b> 적용된다. 등록된 훅 파일은 Claude 가 고칠 수 없어 훅 수정은 사본 구현 → S3 검증 → 사용자 설치 → 통합 확인 순서로 한다. 워크트리 칩 세션은 셸 cwd 를 못 바꾸고, 메인 트리 main 세션은 워크트리 브랜치로의 push 도 막히므로 브레인은 문서 워크트리로 cd 한 다음 호출에서 push 한다.', note))

s.append(Paragraph('6. 세션이 지켜야 할 행동과 자주 하는 실수', h2))
s.append(table([
    ['상황', '하는 일'],
    ['탐색·구상 요청', '코드를 바로 쓰지 않는다. 설계·인터페이스를 정리하고 확정 여부를 확인'],
    ['담당 밖 파일을 고쳐야 결함이 풀림', '고치지 않는다. 파일·줄·이유를 보고서에 적어 팀에 전달'],
    ['명세의 "확인 필요" 표시', '제안 상태의 수치·규칙. 임의로 확정하지 않는다'],
    ['씬 내용 판단', '텍스트로 판단하지 않는다. 프리팹 인스턴스는 씬 파일에 guid 만 있어 컴포넌트가 0개로 보인다 → 에디터나 프리팹으로 확인'],
    ['워크트리 정리', 'git worktree remove 는 미추적 파일만 있어도 거부. 폐기 판정 파일을 먼저 지운다. Unity Library 긴 경로·잠긴 폴더는 사용자에게 수동 삭제 요청'],
    ['분류기가 막음 (Self-Modification, Merge Without Review)', '우회하지 않는다. 파일 전문과 명령을 사용자에게 넘긴다'],
    ['docs 브랜치에 추가 푸시', 'PR 이 이미 머지됐으면 커밋이 사라진다. gh pr view 로 상태 확인 뒤 새 브랜치'],
    ['대화가 길어짐', '"확정된 사안만 요약해 줘" 로 정리 → Docs/Handoff/ 에 인계 → 새 세션'],
], [52 * mm, 123 * mm]))

s.append(Paragraph('7. 문서 지도 — 어디를 읽나', h2))
s.append(table([
    ['알고 싶은 것', '문서'],
    ['하네스 사용법 5분 / 설계 정본(원칙·deny·훅·구멍) / 팀원 다른 CLI', 'Docs/Harness/Harness_Guide.md / Harness_Thin.md / Teammate_CLI_Guide.md'],
    ['프로젝트 요약·구현 상태 / 기획 정본 / 환경·폴더·MCP 절차', 'Docs/SUMMARY.md / 100_game_design.md / 201_common.md'],
    ['담당별 기술 문서 (Jeong 202, Jiho 203, Sleepyeon 204, Yeonju 205) / 서버 API 206 / AI 프롬프트 207', 'Docs/20x_*.md'],
    ['모듈 명세(S2 입력) / 통합 지시(통합 입력) / 검증·구현 보고 / 브레인 인계', 'Docs/Specs/ · Docs/Integration/ · Docs/Reviews/ · Docs/Handoff/'],
], [88 * mm, 87 * mm]))

doc.build(s, onFirstPage=footer, onLaterPages=footer)
print('written', out)
