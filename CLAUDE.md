# CLAUDE.md

이 저장소에서 작업하는 모든 코딩 에이전트(Claude Code, Codex, 그 외)는 **동일한 진입점**을 따른다. 두 에이전트가 같은 요청에 같은 방식으로 응답해야 한다.

## 디바이스/에뮬레이터/빌드/설치/캡처

→ **SSOT: [docs/agents/emulator-loop.md](docs/agents/emulator-loop.md)**

요약 (자세한 건 SSOT 참조):

- 모든 빌드/설치/실행/앱 종료/앱 삭제/캡처는 [scripts/agent-loop/Deploy-AndCapture.ps1](scripts/agent-loop/Deploy-AndCapture.ps1)만 호출한다.
- `dotnet publish`, `adb install`, `adb shell`, `adb exec-out`, `aapt dump badging`을 **직접 호출하지 않는다**. 사용자가 명시적으로 "수동으로 adb …" 라고 했을 때만 예외.
- 에뮬레이터는 **헤드리스(`-no-window`) 금지**. 사용자가 직접 마우스로 컨트롤한다.
- 에뮬레이터 타깃이 필요한데 에뮬레이터가 꺼져 있으면 **에이전트가 일반 창모드로 직접 부팅**한다(`emulator -avd <AVD>`, 헤드리스 금지 유지). `sys.boot_completed=1`까지 최대 5분 대기. 사용자에게 부팅을 떠넘기지 않는다.
- 에뮬레이터는 사용자가 항상 마우스로 회전, 이전(Back), 홈(Home), 최근 앱(Recents)을 조작할 수 있어야 한다. 앱 설치/실행/재실행 시 스크립트가 3-button navigation(`△ ○ □`)을 자동 적용하며, 필요하면 `Deploy-AndCapture.ps1 -Action nav3 -Target emulator`로 수동 복구한다.
- 에뮬레이터 회전이 꼬여 세로/가로가 옆으로 누워 보이면 `Deploy-AndCapture.ps1 -Action orientation -Target emulator`로 자동 회전 잠금 해제와 portrait 기준 복구를 한다. `install`/`launch`/`run`/`all`에서는 스크립트가 이 복구를 자동 적용한다.
- 개발 중 UI 확인처럼 빠른 확인이 목적이면 Release 빌드를 반복하지 말고 `Deploy-AndCapture.ps1 -Action run -Target emulator`를 우선 사용한다. 이 루프는 Debug APK에 어셈블리를 포함해 설치/실행하여 Release AOT/trim 시간을 피한다.
- 사용자가 "최종 APK"를 에뮬레이터에 올려 실행하라고 하면 **Release universal APK**를 사용한다: `Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release`. Debug APK는 Fast Deployment 전제라 APK만 설치하면 `No assemblies found ... .__override__`로 바로 종료될 수 있다.
- 코드 변경 없이 기존 APK 재설치만 필요하면 `-SkipBuild`를 붙여 publish를 생략한다.
- 에뮬레이터에서 앱만 끄라고 하면 `Deploy-AndCapture.ps1 -Action stop -Target emulator`를 사용한다. 에뮬레이터 창/기기는 그대로 둔다.
- 에뮬레이터에서 앱을 지우라고 하면 `Deploy-AndCapture.ps1 -Action uninstall -Target emulator`를 사용한다.
- 현재 프로젝트 앱이 아닌 다른 앱을 지우라고 하면 먼저 `Deploy-AndCapture.ps1 -Action packages -Target emulator`로 패키지명을 확인하고, `-PackageId <패키지명>`으로 명시 삭제한다.
- 에뮬레이터의 △ ○ □ 내비게이션 버튼이 마우스 클릭으로 동작하지 않으면 `Deploy-AndCapture.ps1 -Action nav3 -Target emulator`로 3-button navigation을 적용한다.
- 캡처는 사용자가 화면을 회전 중일 수 있어 기본적으로 회전을 건드리지 않는다.
- 디바이스 라우팅: build/install/launch/all은 연결된 갤럭시와 에뮬레이터를 모두 처리하되 갤럭시를 먼저 처리한다. capture는 에뮬레이터가 있으면 에뮬레이터 1대만 우선 사용하고, 갤럭시에서는 회전을 강제하지 않는다.

매 호출 결과는 [.agent-loop/last-run.json](.agent-loop/)에 기록된다. 새 세션 시작 시 이 파일을 먼저 읽어서 직전 상태를 파악한다.

## 코드 변경 일반

- `docs/quality/` 아래 검증 문서들(emulator-verification.md, release-artifacts.md)은 사실 자료이므로 함부로 수정하지 않는다.
- 사용자 글로벌 룰(`~/.codex/AGENTS.md`, `~/.claude/CLAUDE.md`)을 항상 함께 적용한다 — 특히 "갤럭시 폰용 Android APK는 Release ARM64 Signed APK 우선", PowerShell 안전 룰, C++Builder 빌드 금지 규칙.

## 앱 출시 준비도 평가

- 사용자가 "플레이스토어 출시 가능?", "출시 전 점검", "앱 평가", "행정 제외 품질 평가", "스토어 등록 준비"처럼 앱 출시 준비도를 묻는 경우 프로젝트 로컬 스킬 [.claude/skills/app-release-readiness-review/SKILL.md](.claude/skills/app-release-readiness-review/SKILL.md)를 사용한다.
- 평가는 반드시 두 갈래로 분리한다: 출시 행정 준비도와 앱 자체 기능/성능/UI/사용성 품질 준비도.
- Google Play 정책, Play Console 요구사항, target API 요구사항처럼 바뀔 수 있는 행정 항목은 최종 판단 전에 공식 최신 자료를 확인하거나 `Unverified`로 표시한다.
