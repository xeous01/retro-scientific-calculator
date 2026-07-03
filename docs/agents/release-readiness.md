# Release Readiness — SSOT

이 문서는 RetroScientificCalculator의 Google Play 출시 준비도 평가에 사용한다. `AGENTS.md`/`CLAUDE.md`가 이 문서를 가리킨다.

## 0. 트리거

사용자가 다음 중 하나로 물으면 본 SSOT에 따라 평가한다.

- "플레이스토어 출시 가능?"
- "출시 전 점검"
- "앱 평가"
- "행정 제외 품질 평가"
- "스토어 등록 준비"

해당 평가는 양쪽 로컬 스킬을 사용한다:
- [.claude/skills/app-release-readiness-review/SKILL.md](../../.claude/skills/app-release-readiness-review/SKILL.md)
- [.codex/skills/app-release-readiness-review/SKILL.md](../../.codex/skills/app-release-readiness-review/SKILL.md)

## 1. 평가 분리

평가는 반드시 두 갈래로 분리한다.

| 트랙 | 범위 |
|---|---|
| 출시 행정 준비도 | Play Console 자산, 정책 문서, target API, 서명, 빌드 산출물, 테스트 트랙 준비 |
| 앱 자체 품질 준비도 | 계산 정확성, 회귀 보호, UI/접근성/성능/안정성, 매트릭스/Smoke 통과 여부 |

행정 PASS와 품질 PASS는 별개로 보고한다. 어느 한 쪽만 PASS라면 "출시 가능"이라 말하지 않는다.

## 2. 행정 트랙 핵심 점검

- **APK 빌드 산출물**: `dotnet publish src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj -f net9.0-android -c Release -p:RuntimeIdentifier=android-arm64 -p:AndroidPackageFormat=apk`
  - 출력: `bin/Release/net9.0-android/android-arm64/com.silverbell.retroscicalc-Signed.apk`
- **aapt 검증**: `aapt dump badging`으로 다음 확인
  - `package: name='com.silverbell.retroscicalc'`
  - `native-code: 'arm64-v8a'`
  - `sdkVersion`, `targetSdkVersion`, `versionCode`, `versionName`
  - 서명 알고리즘 (사용자 글로벌 룰의 Release ARM64 Signed APK 기준)
- **Play Console 자산 존재 확인**:
  - [docs/play-store/listing-ko.md](../play-store/listing-ko.md)
  - [docs/play-store/listing-en.md](../play-store/listing-en.md)
  - [docs/play-store/privacy-policy.md](../play-store/privacy-policy.md)
  - [docs/play-store/tester-instructions.md](../play-store/tester-instructions.md)

## 3. 품질 트랙 핵심 점검

- **회귀 보호 항목**(사용자가 반복 회귀를 보고한 영역): 후 새 식, 히스토리 메모 편집, 메모리 표시, CSV 내보내기 호환성, landscape 분할 레이아웃, 폴드 large-screen
- **자동 매트릭스 통과**: `docs/quality/ui-evidence/<오늘>/android-device-matrix-report.md`가 9 모델 × 4 캡처 격자에서 잘림 0, ANR 0, dump 호출 7회 이하/AVD
- **Smoke 골든패스 통과**: `scripts/agent-loop/Smoke-Test.ps1` 7단계 PASS
- **솔루션 적용 확인**: [docs/solutions/performance-issues/disable-android-incremental-install-for-emulator-anr-2026-05-20.md](../solutions/performance-issues/disable-android-incremental-install-for-emulator-anr-2026-05-20.md)의 권고가 현재 빌드/스크립트에 반영
- **실기기 30분 검증**: 실 갤럭시 연결 시점에 [.claude/skills/galaxy-30min-verify/SKILL.md](../../.claude/skills/galaxy-30min-verify/SKILL.md) 또는 [.codex/skills/galaxy-30min-verify/SKILL.md](../../.codex/skills/galaxy-30min-verify/SKILL.md) 수행

## 4. 행정 항목 최신성

Google Play 정책, Play Console 요구사항, target API 요구사항처럼 시간에 따라 바뀌는 항목은 평가 시점에 공식 자료를 확인하거나 `Unverified`로 표시한다. 메모에 기록된 과거 기준을 그대로 "출시 가능"의 근거로 쓰지 않는다.

## 5. 출력 형식

평가 결과는 다음 항목을 포함한다.

1. 행정 트랙 verdict (PASS/BLOCKER/HIGH/MEDIUM/LOW)
2. 품질 트랙 verdict (PASS/BLOCKER/HIGH/MEDIUM/LOW)
3. 각 verdict의 근거 (산출물 경로, 매트릭스 리포트 경로, Smoke 리포트 경로)
4. 다음 조치 권장 (Blocker가 있으면 우선)
