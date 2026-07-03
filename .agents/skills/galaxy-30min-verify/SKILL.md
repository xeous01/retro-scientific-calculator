---
name: galaxy-30min-verify
description: Use for this MAUI Android project when the user asks to verify a Galaxy or other ARM64 Android hardware device for about 30 minutes, install and test a Debug or Release ARM64 signed APK on a real phone, run 실기기 검증, 갤럭시 폰에 올려서 30분 확인, Galaxy hardware test, 출시 전 손으로 확인, or validate real-device behavior, performance, graph rendering, sharing, accessibility, rotation, lifecycle, theme, language, history, units, stats, and crash-log workflows.
---

# Galaxy 30-min Hardware Verify

사용자가 "갤럭시 폰에 올려서 30분 확인", "실기기 검증", "Galaxy hardware test", "출시 전 손으로 확인" 같은 요청을 하면 이 SKILL의 체크리스트를 따른다.

## 언제 사용

- 갤럭시(또는 임의의 arm64-v8a Android 13+) 실기기에 ARM64 Signed APK를 설치한 뒤, 약 30분간 손으로 도는 회귀 확인. 빠른 확인은 Debug ARM64가 기본이고, 사용자가 "Release", "배포용", "스토어용", "최종 호환성 확인"을 명시한 경우에만 Release ARM64를 쓴다.
- 매트릭스(에뮬레이터 9 AVD)는 레이아웃 회귀만 본다. 실기기 동작/성능/그래프 렌더/공유/접근성은 이 SKILL이 본다.

## 사전 조건

- 빠른 확인은 Debug ARM64 signed APK가 빌드돼 있으면 재사용한다:
  ```powershell
  .\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug -SkipBuild
  ```
- Release/배포/스토어/최종 호환성 확인은 Release ARM64 signed APK가 빌드돼 있어야 함:
  ```powershell
  dotnet publish src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj `
    -f net9.0-android -c Release `
    -p:AndroidPackageFormat=apk -p:RuntimeIdentifier=android-arm64
  ```
  산출물: `src\ScientificCalculator.Mobile\bin\Release\net9.0-android\android-arm64\com.silverbell.retroscicalc-Signed.apk`.
- 사용자가 폰을 USB 또는 무선으로 연결, `adb devices`에 잡힘.
- 설치는 SSOT 절차: 빠른 확인은 `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug`, 기존 Debug ARM64 APK 재사용은 `-SkipBuild`. Release/배포/스토어/최종 호환성 확인은 `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release`.
- 시스템 설정 변경 금지: 내비게이션 모드, density/해상도 override, 개발자 옵션성 설정은 에이전트가 바꾸지 않는다.
- 회전은 예외적으로 허용: UI 검증을 위해 에이전트가 세로/가로 전환을 수행할 수 있다. `capture -Both -Target galaxy`처럼 임시 회전 설정을 바꾸면 캡처 후 원래 회전 설정을 복구한다.
- 앱 내부 조작은 허용: SCI/과학 버튼 탭, 앱 내부 화면 전환, 현재 화면 캡처는 가능하다.

## 테스트 세션 정보 (기록할 항목)

- Device model
- Android version
- One UI version
- APK SHA-256
- Test start / end time (target ≥ 30 min)
- Tester

## 검증 체크리스트

### 1. Cold start (목표 < 1.5초)
- [ ] 설치 후 첫 launch: ____ ms
- [ ] 두 번째 launch (warm): ____ ms
- [ ] crash dialog / ANR 없음

### 2. 기본 계산 흐름
- [ ] `1000+2` 입력 시 live preview `= 1,002` 표시
- [ ] `1000+2` 뒤에 `+(` 추가해도 `= 1,002` 유지 (`0`으로 fallback 안 함)
- [ ] `√(2)` → `1.4142135…`
- [ ] DEG 모드에서 `sin(30)` → `0.5` 정확
- [ ] `1/0` → "0으로 나눌 수 없습니다" (한국어 에러)

### 3. 히스토리 + 메모
- [ ] LCD에 mini history 마지막 3개 표시
- [ ] HIST 탭 시 전체 히스토리 sheet 열림
- [ ] 메모(✎) 편집 후 sheet 재오픈 시 persist
- [ ] 단일 항목 삭제(✕) 시 그 항목만 사라짐
- [ ] CLEAR 확인 후 비워짐, 앱 재시작 시 빈 상태 유지

### 4. 단위 변환
- [ ] Units 페이지 한국어 라벨("미터 (m)", "평", …)
- [ ] `1 mi → km` = `1.609344`
- [ ] `1 평 → m²` ≈ `3.3057851`
- [ ] `100 °F → °C` ≈ `37.7777`
- [ ] 즐겨찾기 핀, 앱 재시작 후 유지

### 5. 통계
- [ ] One-var: `1 2 3 4 5` 붙여넣기 → Mean=3, Median=3, StdDev≈1.414
- [ ] One-var: 13 지표(Count..Kurtosis) 표시
- [ ] Two-var: `1,2` `2,4` `3,6` `4,8` `5,10` → Slope=2, R²=1
- [ ] 결과 복사 → 노트앱 붙여넣기 일치

### 6. 그래프
- [ ] 기본 sin(x), cos(x) range -10..10 렌더
- [ ] Pinch-zoom out → X/Y range 확장, grid tick 갱신
- [ ] Pan → viewport 이동, 플리커 없음
- [ ] 두 번째 함수(cos(x)) 활성, legend에 두 줄 표시
- [ ] `tan(x)` 불연속점(±π/2)에서 선이 끊김
- [ ] Share PNG → Gallery/KakaoTalk 등에 렌더

### 7. 테마 + 언어
- [ ] Settings → Casio Green / Pure Dark / Solar Light / Sepia 전환. 각 테마마다 main / history / units / stats / graph 모두 색 변경 (그래프 곡선 색 포함). 테마당 1장 캡처.
- [ ] Android 시스템 언어 한국어 ↔ 영어 전환. 모든 라벨이 따라감.
- [ ] launcher 라벨: 한국어 시스템에서 `레트로 공학용 계산기`, 영어 시스템에서 `Retro Scientific Calculator`.

### 8. 회전 + 접근성
- [ ] 10번 회전, 플리커 / crash 없음, 키패드 부드럽게 재배치
- [ ] TalkBack 활성. `1`, `+`, `2`, `=` 탭. "1, plus, 2, equals 3" 또는 한국어 등가 발화
- [ ] 시스템 폰트 크기 200%. 키패드 잘림 0, equals 키 탭 가능

### 9. 백그라운드 / 라이프사이클
- [ ] 계산 중 Home → 복귀: 식 + live preview 복원
- [ ] Recents에서 kill → 재실행: 마지막 history 복원

### 10. 크래시 로그 (debug build 한정)
- [ ] `adb shell am start --es forceCrashLog true -n com.silverbell.retroscicalc/...MainActivity`로 강제 크래시
- [ ] 재실행 → logcat에 `Crash log present: …/files/crash.log`

## 결과 정리

- Working as expected: ____
- Issues observed: ____
- Screenshots: ____ (가능하면 `docs/quality/ui-evidence/<날짜>-galaxy/` 또는 사용자 지정 폴더에 저장)

## 글로벌 룰과의 관계

- 갤럭시 빠른 확인 설치는 이 프로젝트 로컬 룰에 따라 Debug ARM64 Signed APK가 기본이다. Release ARM64 Signed APK는 사용자가 Release/배포/스토어/최종 호환성 확인을 명시한 경우에만 사용한다.
- 회전/조작은 사용자 또는 에이전트가 수행할 수 있다. 에이전트가 실기기 회전 설정을 임시로 바꾸면 캡처 후 원래 설정을 복구한다.
- SSOT `docs/agents/emulator-loop.md`의 단일 AVD 절차와 헷갈리지 말 것: 이 SKILL은 **실기기** 한정, SSOT 매트릭스는 **에뮬레이터 9 AVD** 자동화.
