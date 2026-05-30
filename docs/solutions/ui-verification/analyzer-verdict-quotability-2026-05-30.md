---
module: agent-loop
date: 2026-05-30
last_updated: 2026-05-30
problem_type: design_issue
component: tooling
severity: high
symptoms:
  - "캡처를 '양호/클리핑 없음/비례 OK'로 보고했으나 analyzer의 lcd 클리핑 게이트는 FAIL이었다"
  - "요약 표에 비율 편차(ratioDeviations) FAIL만 나오고 lcd/buttons/labels/gaps/overlap/sciVisible 게이트가 통째로 빠졌다"
  - "한 게이트(miniHistory) PASS를 보고 다른 게이트(lcd 클리핑)도 OK라 일반화했다"
  - "세로만 보고 캡처 전체를 OK라 했는데 가로 lcd가 FAIL이었다"
root_cause: missing_workflow_step
resolution_type: workflow_improvement
related_components:
  - analyzer
  - agent-loop
  - android-ui-visual-qa
tags:
  - analyzer
  - verdict
  - reporting-integrity
  - gates
  - visual-qa
---

# Analyzer 판정 보고 무결성 — 게이트 부분추출 + 눈대중 OK 금지

## Problem

Android 디바이스 매트릭스 캡처를 사람/LLM이 요약 보고할 때, analyzer의 캡처별 verdict 중 **일부 게이트만 뽑아** 판정을 만들면 다른 게이트의 FAIL/WARN이 통째로 사라진다. 2026-05-30, `classic_16x9`(16:9) 신규 기기 캡처를 "5종 모두 클리핑 없음 / LCD 내부 비례 OK / 양호"로 보고했으나, 실제로는 `lcd` 클리핑 게이트가 **FAIL**(결과 텍스트 패딩 0dp), `midrange_18x9` 세로는 `lcd` WARN(3.8dp), `budget_hdpi` 가로는 `lcd` FAIL(1.3dp)이었다.

## Symptoms

- 요약용 즉석 py/jq 스크립트가 `ratioDeviations`(비율 편차)의 FAIL만 뽑아, `lcd`/`buttons`/`labels`/`gaps`/`overlap`/`sciVisible` 같은 **별도 게이트 verdict가 표에 한 번도 안 나타남**.
- 그 상태에서 "miniHistory 메트릭 PASS" + 스크린샷 눈대중만 보고 "양호/클리핑 없음"으로 일반화.
- per-capture 표의 `overall`은 FAIL로 맞게 적혔지만, 산문에서 모순되게 "양호"라고 씀.

## What Didn't Work

- "다음부터 조심" 식의 다짐 — 룰에 구멍이 있으면 재발한다. 당시 `android-ui-visual-qa` 스킬은 금지어로 `문제없음/OK/통과/good`만 두고 **`양호`/`클리핑 없음`/`비례 OK`는 누락**, **부분 추출 금지**·**전체 verdict 인용 의무** 규칙도 없었다.

## Solution

3중 방어로 구조적으로 차단:

1. **도구(기계)**: `scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1`에 `Format-CompactSummary` + 콘솔 per-capture 한 줄 출력 추가. 7개 게이트(`lcd/buttons/labels/gaps/overlap/sciVisible` + `ratio`)를 루프로 전수 검사해 `slug mode orient OVERALL | non-PASS: lcd=FAIL(pad=0), ratio=FAIL[...]` 형식으로 출력. non-PASS만 보려면 `-FailuresOnly`. (주의: 스위치명을 `-Summary`로 하면 기존 `$summary` 변수와 PowerShell 대소문자-무시 충돌로 `[switch]`에 OrderedDictionary 대입 에러가 난다 → `-FailuresOnly` 사용.)
2. **룰(행동)**: `android-ui-visual-qa` SKILL.md(.claude + .codex)에 `## 보고 무결성` 섹션 — 전체 verdict 인용 의무, 부분 추출 금지, 금지어에 `양호/클리핑 없음/비례 OK/깨끗함/정상/이상 없음` 추가, 게이트 독립성(`miniHistory PASS ≠ lcd PASS`), 다건 요약 시 모든 non-PASS 게이트명 명시, 세로/가로 둘 다 확인. `baseline-ratio-compare`에는 포인터.
3. **학습(지속)**: 이 문서.

## Why This Works

분석기가 **모든 게이트를 한 줄로** 내놓으니 보고자가 손으로 일부만 뽑을 이유·여지가 없다. `overall`이 줄 맨 앞에 있어 PASS가 아니면 즉시 보이고, non-PASS 게이트가 전부 나열돼 `lcd` 같은 비-비율 게이트를 빠뜨릴 수 없다. 룰은 "양호" 부류 단정을 `overall == PASS`로 묶어 눈대중 OK를 봉쇄한다.

## Prevention

- 캡처 판정 보고 시 analyzer의 캡처별 **전체 게이트 한 줄**(`-FailuresOnly`) 또는 `analysis.md` 행을 인용한다. `ratioDeviations`만 뽑지 않는다.
- 한 게이트 PASS로 다른 게이트/overall을 OK라 하지 않는다. "클리핑 없음"은 `lcd == PASS`일 때만.
- 새 메트릭(예: miniHistory)을 추가했다고 그 메트릭 PASS = 캡처 OK가 아니다. 기존 게이트를 함께 본다.
