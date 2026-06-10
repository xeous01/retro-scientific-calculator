---
module: agent-loop
date: 2026-06-10
last_updated: 2026-06-10
problem_type: process_failure
component: tooling
severity: high
symptoms:
  - "evidence PNG 정리에서 keep-set이 0인데 그대로 삭제가 실행되어 runlog 참조 PNG 52장 포함 282장 전량 삭제"
  - "사전 조회(Python)는 성공했는데 삭제(PowerShell)는 다른 키 패턴을 읽어 빈 keep-set 생성"
  - "ui-evidence PNG는 gitignore 대상이라 git 복구 불가 → 전체 매트릭스 재캡처(~75분)로만 복구"
root_cause: missing_guard_before_destructive_operation
resolution_type: workflow_improvement
related_components:
  - agent-loop
  - Capture-AndroidDeviceMatrix
  - android-device-matrix-runlog
tags:
  - evidence-cleanup
  - destructive-command-guard
  - powershell-safety
  - runlog-schema
---

# Evidence PNG 정리 — keep-set 가드 없는 삭제로 전량 손실

## Problem

2026-06-10, `docs/quality/ui-evidence/<날짜>/`의 stale PNG 정리에서 "최종 runlog가 참조하는 PNG만 남기고 삭제"를 한 PowerShell 명령으로 실행했다. keep-set을 runlog에서 만들 때 존재하지 않는 `captures[]` 배열을 읽어 **keep-set이 0**이 되었고, 가드가 없어 보존 대상 52장을 포함한 **282장 전량이 삭제**됐다. ui-evidence PNG는 `.gitignore` 대상이라 git으로 복구할 수 없었고, 같은 APK로 전체 매트릭스를 재실행(~75분)해서만 복구했다.

## Root Cause

1. **스키마 가정 미검증**: 매트릭스 runlog(`android-device-matrix-runlog.json`)의 캡처 참조는 `results[].captures[]`가 아니라 **`results[].portraitBasic / portraitSci / landscapeBasic / landscapeSci`** 직접 키다(메타는 `*Meta`). 사전 조회용 Python 스크립트는 두 키 패턴을 모두 읽어 우연히 성공했지만, 삭제용 PowerShell에는 `captures[]` 패턴만 옮겨 적었다.
2. **파괴 작업 전 keep-set 크기 가드 부재**: `Keep=0`이 출력에 보였는데도 같은 명령 안에서 삭제가 이미 실행됐다. 조회·검증과 삭제를 한 명령에 합쳐 중간 확인 지점이 없었다.

## What Didn't Work

- "사전 조회 스크립트가 52장을 찾았으니 삭제 명령도 같은 결과일 것"이라는 가정. 두 스크립트는 언어도 키 패턴도 달랐다.
- 삭제와 카운트 출력을 한 명령으로 묶기. 출력을 보고 멈출 기회가 없다.

## Solution

evidence 정리는 반드시 **2단계로 분리**한다:

1. **1단계(부작용 없음)**: keep-set을 만들고 검증만 한다. 최소 가드:
   - `keep-set 크기 == runlog 참조 수 × 2`(원본+scale)인지 확인. 기대치 미만이면 **삭제 진행 금지**.
   - keep-set의 각 파일이 실제로 폴더에 존재하는지 확인(스키마 오인 시 여기서 0 매치로 걸린다).
2. **2단계(삭제)**: 1단계 검증을 통과한 keep-set으로만 삭제. 삭제 직전에도 `if ($keep.Count -eq 0) { throw }` 가드를 넣는다.

runlog 캡처 참조 키(스키마 박제, 2026-06-10 기준):

```text
results[] : slug, status, portraitBasic, portraitSci, landscapeBasic, landscapeSci,
            portraitBasicMeta, portraitSciMeta, landscapeBasicMeta, landscapeSciMeta, ...
(captures[] 배열은 존재하지 않는다)
```

## Prevention

- 전역 "PowerShell 검증 안전" 룰의 적용 범위를 넓혀 생각한다: 검증식 문법 오류만이 아니라 **빈 결과 집합(0건 매치)도 파괴 작업의 중단 조건**이다.
- 복구 가능성을 삭제 전에 판단한다: 대상이 git 추적이면 사고여도 복구 가능, **gitignore 대상이면 가드 기준을 한 단계 높인다**(미리보기 출력 후 별도 명령으로 삭제).
- JSON 스키마를 코드로 옮길 때는 같은 키 접근을 같은 세션에서 **한 번 실제 출력으로 확인**한 뒤 파괴 작업에 사용한다.
