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
- 개발 중 UI 확인처럼 빠른 확인이 목적이면 Release 빌드를 반복하지 말고 최적화 루프를 우선 사용한다: `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment`. 이 모드는 Debug emulator 전용이며, 실패하면 스크립트가 Embedded 안정 루프로 1회 fallback한다.
- 안정성 재확인이나 FastDeployment가 부적합한 경우에는 `Deploy-AndCapture.ps1 -Action run -Target emulator` 기본 Embedded 루프를 사용한다.
- 코드 변경 없이 현재 설치된 앱을 다시 전면으로 띄우는 확인이면 `Deploy-AndCapture.ps1 -Action launch -Target emulator -WarmLaunch`를 사용한다. 이 모드는 `force-stop`과 에뮬레이터 `nav3/orientation` 사전 복구를 생략하므로 콜드 스타트/회전 복구 검증에는 쓰지 않는다.
- 빠른 에뮬레이터 루프가 느려지면 타임아웃부터 늘리지 말고 `last-run.json`의 `buildSeconds/installSeconds/syncSeconds/launchSeconds`, `androidTotalTimeMs`, `androidWaitTimeMs`, `fallbackUsed`, `installSkipped`, `fastDeployCacheHit`로 병목을 분리한다. FastDeployment는 APK hash가 같으면 앱 데이터의 `.agent-loop-apk.sha256` marker를 보고 install을 건너뛰고, asset manifest가 이전 실행과 같으면 `.agent-loop-fastdeploy.sha256` marker를 보고 `.__override__` push/copy를 건너뛴다. 정상 캐시 hit 기준은 `installSkipped=true`, `fastDeployCacheHit=true`, `syncSeconds` 약 1-3초대이며, 2026-05-20 검증 기준 전체 push는 `37.9s`, 캐시 hit는 `1.7s`였다. `syncSeconds`가 계속 크면 manifest가 매번 바뀌는지부터 확인한다. 빌드 병목은 SSOT대로 `/nr:false`, `UseSharedCompilation=false` 유지와 잔류 MSBuild/VBCSCompiler 확인을 우선한다.
- 에뮬레이터 캡처/실행 중 `System UI isn't responding` 팝업이 보이거나 `androidWaitTimeMs`/`launchSeconds`가 반복적으로 15초 이상이면 앱 버그로 단정하지 않는다. 먼저 AVD 성능 설정을 확인한다: `hw.gpu.enabled=yes`, `hw.gpu.mode=host`, `hw.ramSize` 최소 `3072M`, `vm.heapSize` 최소 `512M`, 검증용 해상도는 대략 `1080x2340`/`420dpi` 수준을 권장한다. `CalcPreview_Pixel6Pro`가 예전 고해상도 `1440x3120`/`560dpi`, RAM `1536M`, GPU off 조합으로 돌아가면 System UI ANR과 느린 런치가 재발할 수 있으므로 설정을 낮춘 뒤 일반 창모드로 재부팅하고 `launch`/`capture`로 재확인한다.
- FastDeployment가 스크립트 내부 fallback 없이 `assets missing`, `INSTALL_FAILED_INSUFFICIENT_STORAGE`, 설치 위치 override 실패 같은 빌드/설치/동기화 인프라 오류로 중단되면 즉시 Embedded `run`으로 덮어 재시도하지 않는다. 먼저 `last-run.json`과 콘솔 오류를 기준으로 원인을 보고하고, stale 산출물/에뮬레이터 저장공간/앱 삭제 후 재설치 같은 정리 조치를 별도 단계로 진행한다.
- 이 프로젝트에서 에뮬레이터에 앱/APK를 올려 확인하라는 요청은 기본적으로 **Debug fast loop**를 사용한다: `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment`. 사용자가 명시적으로 "Release", "배포용", "스토어용", "갤럭시 설치용"이라고 한 경우에만 Release를 사용한다.
- 코드 변경 없이 기존 APK 재설치만 필요하면 `-SkipBuild`를 붙여 publish를 생략한다.
- 에뮬레이터에서 앱만 끄라고 하면 `Deploy-AndCapture.ps1 -Action stop -Target emulator`를 사용한다. 에뮬레이터 창/기기는 그대로 둔다.
- 에뮬레이터에서 앱을 지우라고 하면 `Deploy-AndCapture.ps1 -Action uninstall -Target emulator`를 사용한다.
- 현재 프로젝트 앱이 아닌 다른 앱을 지우라고 하면 먼저 `Deploy-AndCapture.ps1 -Action packages -Target emulator`로 패키지명을 확인하고, `-PackageId <패키지명>`으로 명시 삭제한다.
- 에뮬레이터의 △ ○ □ 내비게이션 버튼이 마우스 클릭으로 동작하지 않으면 `Deploy-AndCapture.ps1 -Action nav3 -Target emulator`로 3-button navigation을 적용한다.
- 캡처는 사용자가 화면을 회전 중일 수 있어 기본적으로 회전을 건드리지 않는다.
- `capture -Both`는 에뮬레이터 회전을 강제로 바꾸므로 일반 UI 확인 중 반복 사용하지 않는다. 꼭 사용했다면 스크립트의 자동 복구에 더해 마지막에 `Deploy-AndCapture.ps1 -Action orientation -Target emulator` 또는 `run`/`launch` 루프로 사용자가 마우스로 조작 가능한 정상 portrait 기준 상태인지 확인한다.
- 디바이스 라우팅: build/install/launch/all은 연결된 갤럭시와 에뮬레이터를 모두 처리하되 갤럭시를 먼저 처리한다. capture는 에뮬레이터가 있으면 에뮬레이터 1대만 우선 사용하고, 갤럭시에서는 회전을 강제하지 않는다.

매 호출 결과는 [.agent-loop/last-run.json](.agent-loop/)에 기록된다. 새 세션 시작 시 이 파일을 먼저 읽어서 직전 상태를 파악한다.
에뮬레이터 빌드/설치/실행/캡처 요청에는 프로젝트 로컬 스킬 [.claude/skills/android-emulator-fast-loop/SKILL.md](.claude/skills/android-emulator-fast-loop/SKILL.md)를 사용한다.

## 코드 변경 일반

- `docs/quality/` 아래 검증 문서들(emulator-verification.md, release-artifacts.md)은 사실 자료이므로 함부로 수정하지 않는다.
- 사용자 글로벌 룰(`~/.codex/AGENTS.md`, `~/.claude/CLAUDE.md`)을 항상 함께 적용한다 — 특히 "갤럭시 폰용 Android APK는 Release ARM64 Signed APK 우선", PowerShell 안전 룰, C++Builder 빌드 금지 규칙.

## 작업 정리 / 액기스 유지

- 반복 최적화, 디버깅, UI 실험이 끝나면 중간 계획서, 임시 브레인스토밍 산출물, 실험용 파일, 참조되지 않는 첨부 파일은 정리한다.
- 단, 실제 동작을 바꾸는 코드, 회귀를 막는 테스트, 프로젝트 SSOT 문서, Codex/Claude 양쪽 로컬 스킬, 재사용 가능한 해결 지식 문서는 남긴다.
- 삭제 전에는 `rg` 등으로 참조 여부를 확인하고, 삭제 후에는 관련 테스트 또는 전체 테스트를 실행한다.
- `docs/quality/` 아래 검증 사실 자료는 작업 정리 명목으로 함부로 삭제하지 않는다.
- Codex와 Claude가 같은 정리 기준을 따르도록 `AGENTS.md`와 `CLAUDE.md`의 내용은 함께 맞춘다.

## 앱 출시 준비도 평가

- 사용자가 "플레이스토어 출시 가능?", "출시 전 점검", "앱 평가", "행정 제외 품질 평가", "스토어 등록 준비"처럼 앱 출시 준비도를 묻는 경우 프로젝트 로컬 스킬 [.claude/skills/app-release-readiness-review/SKILL.md](.claude/skills/app-release-readiness-review/SKILL.md)를 사용한다.
- 평가는 반드시 두 갈래로 분리한다: 출시 행정 준비도와 앱 자체 기능/성능/UI/사용성 품질 준비도.
- Google Play 정책, Play Console 요구사항, target API 요구사항처럼 바뀔 수 있는 행정 항목은 최종 판단 전에 공식 최신 자료를 확인하거나 `Unverified`로 표시한다.
