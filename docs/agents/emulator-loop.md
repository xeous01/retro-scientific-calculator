# Agent Emulator/Device Loop — SSOT

이 문서는 Claude Code와 Codex 어느 쪽이 작업하든 **동일하게** 따라야 할 절차다. 양쪽 진입점(`AGENTS.md`, `CLAUDE.md`)이 이 파일을 가리킨다. 이 문서가 바뀌면 두 에이전트의 행동도 같이 바뀐다.

대상 프로젝트: [src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj](../../src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj)
패키지: `com.seongji.retroscicalc`
Activity: `com.seongji.retroscicalc/crc641f84ad03e3d4c730.MainActivity`

---

## 0. 절대 규칙

- 디바이스/에뮬레이터/빌드/설치/실행/앱 종료/앱 삭제/캡처와 관련된 모든 호출은 [scripts/agent-loop/Deploy-AndCapture.ps1](../../scripts/agent-loop/Deploy-AndCapture.ps1)을 통해서만 한다.
- `dotnet publish`, `adb install`, `adb shell`, `adb exec-out`, `aapt dump badging`을 **직접 호출하지 않는다**. 사용자가 명시적으로 "수동으로 adb …" 같이 요청했을 때만 예외.
- 헤드리스 에뮬레이터(`-no-window`)는 **사용하지 않는다**. 사용자가 마우스로 직접 컨트롤하는 GUI 창을 항상 띄워둔다.
- **에뮬레이터 타깃 작업(`-Target emulator`, 자동 라우팅으로 에뮬레이터가 필요한 `all`/`install`/`launch`/`capture` 포함)을 수행해야 하는데 `adb devices`에 에뮬레이터가 없으면, 에이전트가 직접 `emulator.exe -avd <AVD> -netdelay none -netspeed full`로 일반 창모드 부팅을 시작한다.** 부팅은 백그라운드 프로세스로 띄우고, `emulator-*` 시리얼이 잡힌 뒤 `adb -s <serial> shell getprop sys.boot_completed`이 `1`이 될 때까지 최대 5분 폴링한다. 타임아웃이면 사용자에게 보고하고 중단. AVD 선택은 `emulator -list-avds` 결과의 첫 번째를 기본으로 하되, 사용자가 특정 AVD를 지정했으면 그것을 쓴다. **사용자에게 부팅을 떠넘기지 않는다.**
- 에뮬레이터는 사용자가 항상 마우스로 **회전, 이전(Back), 홈(Home), 최근 앱(Recents)** 을 조작할 수 있는 상태여야 한다. 앱 설치/실행/재실행을 수행할 때는 `Deploy-AndCapture.ps1`이 먼저 `nav3` 상태를 적용해 화면 하단에 큰 `△ ○ □` 3-button navigation bar가 보이게 한다. 오른쪽 툴바의 작은 `△ ○ □`만 믿지 않는다.
- 에뮬레이터 회전이 꼬여서 가로/세로가 옆으로 누워 보이거나, 세로 화면이 가로 방향으로 보이면 **회전 잠금 상태를 즉시 풀고 portrait 기준으로 복구**한다. `Deploy-AndCapture.ps1`은 에뮬레이터 `install`/`launch`/`run`/`all` 전에 `nav3`와 함께 `orientation` 복구를 자동 적용한다. 수동 복구가 필요하면 `Deploy-AndCapture.ps1 -Action orientation -Target emulator`를 사용한다. 이 동작은 갤럭시 실기기에는 적용하지 않는다.
- 사용자가 "확인해줘", "에뮬레이터에서 봐줘", "수정 후 빠르게 띄워줘"처럼 개발 중 UI 확인을 요청하면 **빠른 에뮬레이터 루프**를 우선 사용한다: `Deploy-AndCapture.ps1 -Action run -Target emulator`. 이 루프는 Debug APK에 어셈블리를 포함해 설치/실행하므로 Release AOT/trim 시간을 피한다.
- 사용자가 "최종 APK", "최종 apk 실행", "APK 올려줘", "에뮬레이터에 설치해서 띄워줘"라고 하면 에뮬레이터에서도 **Release universal APK**를 빌드/설치/실행한다: `Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release`. Debug APK는 Fast Deployment 전제라 APK만 설치하면 `No assemblies found in ... .__override__`로 바로 종료될 수 있다. 단, 개발 중 빠른 확인은 위 `run` 액션을 쓴다.
- 코드가 바뀌지 않았고 기존 APK를 다시 설치/실행만 하면 되는 경우 `-SkipBuild`를 붙여 publish를 생략한다. 예: `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release -SkipBuild`.
- 캡처는 사용자가 화면을 회전 중일 수 있으므로 **기본적으로 회전을 건드리지 않는다**. 양방향 비교가 꼭 필요할 때만 `-Both` 플래그.
- 갤럭시(실기기)에서는 회전 강제 자체를 거부한다. 사용자가 폰을 손으로 돌리고 있을 수 있다.

## 1. 디바이스 라우팅

`scripts/agent-loop/Deploy-AndCapture.ps1`이 `adb devices` 출력을 파싱한다. serial이 `emulator-`로 시작하면 emulator, 그 외엔 galaxy(실기기)로 분류.

| Action | 양쪽 다 연결 | 갤럭시만 | 에뮬만 | 0대 |
|---|---|---|---|---|
| `build` | 양쪽 APK 모두 빌드 | Release ARM64 | 에뮬레이터 기본 빌드. 최종 APK 요청이면 Release universal | 종료코드 2 |
| `install` / `launch` / `all` | **양쪽 동시 install** (각각 적합한 APK) | 갤럭시만 | 에뮬만. 최종 APK 요청이면 `-Configuration Release` 필수 | 종료코드 2 |
| `run` | 에뮬레이터만 사용 | 지원 안 함 | Debug embedded APK 빌드/설치/실행 | 종료코드 2 |
| `stop` | 양쪽 앱 종료 | 갤럭시 앱 종료 | 에뮬레이터 앱 종료 | 종료코드 2 |
| `uninstall` | 양쪽 앱 삭제 | 갤럭시 앱 삭제 | 에뮬레이터 앱 삭제 | 종료코드 2 |
| `packages` | 사용자 설치 패키지 목록 | 갤럭시 패키지 목록 | 에뮬레이터 패키지 목록 | 종료코드 2 |
| `nav3` | 지원 안 함 | 지원 안 함 | 3-button navigation 적용 | 종료코드 2 |
| `orientation` | 지원 안 함 | 지원 안 함 | 자동 회전 잠금 해제 + portrait 기준 복구 | 종료코드 2 |
| `capture` | **에뮬레이터 우선** 1대만 | 갤럭시 (회전 옵션 거부) | 에뮬만 | 종료코드 2 |

`-Target emulator|galaxy|both` 명시는 자동 라우팅을 override 한다.

## 2. 빌드 매트릭스

| 디바이스 | 컨피그 | publish 인자 | 산출물 경로 |
|---|---|---|---|
| galaxy (실기기) | Release | `-c Release -p:RuntimeIdentifier=android-arm64 -p:AndroidPackageFormat=apk` | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk` |
| emulator | Release (최종 APK/사용자 확인용) | `-c Release` (universal, x86_64 포함) | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/com.seongji.retroscicalc-Signed.apk` |
| emulator | Debug fast run (개발 중 UI 확인) | `dotnet build -c Debug -p:EmbedAssembliesIntoApk=true -p:AndroidPackageFormat=apk` | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/com.seongji.retroscicalc-Signed.apk` |
| emulator | Debug (개발용만) | `-c Debug` (Fast Deployment 전제일 수 있음) | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/com.seongji.retroscicalc-Signed.apk` |

에뮬레이터에서 Debug APK를 직접 설치한 뒤 앱이 뜨다가 바로 내려가고 로그에 `No assemblies found in '/data/user/0/com.seongji.retroscicalc/files/.__override__/...'`가 나오면 앱 코드 문제가 아니라 잘못된 설치 방식이다. 이때는 Debug APK로 재시도하지 말고 Release universal APK로 다시 실행한다:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release
```

세부 사실 검증은 [docs/quality/release-artifacts.md](../quality/release-artifacts.md), [docs/quality/emulator-verification.md](../quality/emulator-verification.md) 참조.

## 3. 캡처 정책

- 기본은 안 찍는다. UI 변경 직후처럼 시각 검증이 필요할 때만 1회.
- 호출: `Deploy-AndCapture.ps1 -Action capture -Label <kebab-case>`
- 양방향 비교가 꼭 필요할 때만 `-Both`. 갤럭시 타깃에서는 무시된다.
- `adb shell screencap`은 디바이스 framebuffer를 직접 읽으므로, **에뮬레이터 윈도우가 다른 앱에 덮여 있거나 최소화돼 있어도 정상 캡처된다**. 호스트 데스크탑 z-order와 무관.
- 안 되는 경우는 두 가지뿐: ① 디바이스가 잠금/부팅 화면일 때(그 화면이 찍힘), ② 에뮬 창을 X로 닫아서 qemu 프로세스가 죽었을 때(`adb devices`에서 사라짐).

저장 경로: `docs/quality/ui-evidence/<YYYY-MM-DD>/<label>-<HHmmss>-<orientation>.png`
`<orientation>`은 `current` | `portrait` | `landscape` 중 하나.

`.gitignore`가 `*.png`를 무시하므로 캡처는 기본적으로 커밋 대상이 아니다. 증거로 남길 게 필요하면 `git add -f`.

## 4. 상태 공유

매 실행 종료 시 [.agent-loop/last-run.json](../../.agent-loop/) 갱신:

```jsonc
{
  "timestamp": "2026-05-17T14:23:45+09:00",
  "action": "all",
  "results": [
    { "target": "galaxy", "serial": "R5CT21P7QQA", "configuration": "Release",
      "apk": "src/.../android-arm64/com.seongji.retroscicalc-Signed.apk",
      "buildExit": 0, "installExit": 0, "launchExit": 0 },
    { "target": "emulator", "serial": "emulator-5554", "configuration": "Release",
      "apk": "src/.../Release/net9.0-android/com.seongji.retroscicalc-Signed.apk",
      "buildExit": 0, "installExit": 0, "launchExit": 0 }
  ],
  "lastCapture": null
}
```

두 에이전트는 새 세션 시작 시 이 파일을 먼저 읽어서 "직전 빌드/설치/캡처가 무엇이었는지" 안다.

## 5. 사용 예

```powershell
# 진단 — adb/dotnet/aapt 경로, 디바이스 목록, 부팅 완료/잠금 상태
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action doctor

# 개발 중 빠른 에뮬레이터 UI 확인 — Release AOT/trim 생략
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator

# 코드 수정 후 표준 루프 — 연결된 디바이스(들)에 맞춰 빌드/설치/실행
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all

# 에뮬레이터에 최종 APK를 올리고 실행 — 사용자가 "최종 APK"라고 하면 이 명령을 우선 사용
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release

# 에뮬레이터에서 앱만 종료 — 에뮬레이터 창/기기는 그대로 둠
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action stop -Target emulator

# 에뮬레이터에서 앱 삭제 — 패키지와 앱 데이터가 제거됨
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action uninstall -Target emulator

# 에뮬레이터에서 특정 앱 삭제 — 먼저 패키지명을 확인한 뒤 명시 삭제
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action packages -Target emulator
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action uninstall -Target emulator -PackageId com.local.scientificcalculator

# 에뮬레이터 내비게이션 버튼을 마우스로 클릭 가능하게 설정
# install / launch / all 에서는 자동 적용되지만, 수동 복구가 필요하면 이 명령 사용
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action nav3 -Target emulator

# 에뮬레이터 회전이 꼬여 세로/가로가 옆으로 누워 보일 때 복구
# install / launch / run / all 에서는 자동 적용된다
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action orientation -Target emulator

# 현재 화면 한 장 (회전 안 건드림)
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Label graph-trace

# portrait + landscape 둘 다 (에뮬만)
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Label theme-engineer -Both

# 명시 타깃
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator -Label smoke

# 코드 변경 없이 기존 APK 재설치 — publish 생략
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release -SkipBuild
```

## 6. 실패 시 진단 순서

1. `Deploy-AndCapture.ps1 -Action doctor` 실행 결과를 사용자에게 보여준다.
2. `adb devices` 원시 출력을 첨부한다.
3. 종료 코드 의미: `2`=디바이스 없음/모호, `3`=빌드 실패, `4`=설치 실패, `5`=캡처 실패.
4. 실행 직후 홈 화면으로 돌아오거나 크래시 다이얼로그가 뜨면 logcat에서 `No assemblies found` / `.__override__` / `SIGABRT`를 먼저 확인한다. 이 패턴이면 Debug Fast Deployment APK를 APK-only 방식으로 설치한 것이므로 `-Configuration Release`로 다시 실행한다.
5. 양쪽 동시 동작 중 한쪽만 실패하면 큰 번호 우선. last-run.json에 양쪽 결과 모두 남는다.

## 7. 글로벌 룰과의 관계

사용자 글로벌 룰의 "갤럭시=Release ARM64 Signed APK 우선, `*-Signed.apk` 정확 경로 보고"는 갤럭시 타깃에서 그대로 유지한다. 에뮬레이터에서 사용자가 최종 APK 실행을 원하면 Release universal APK를 사용한다. Debug 다중ABI는 개발용 예외이며, Fast Deployment 파일 동기화 없이 APK만 설치해 최종 확인에 쓰지 않는다. 두 디바이스 동시 install 시 두 *-Signed.apk 경로를 모두 보고한다.

PowerShell 호출 시 사용자 글로벌의 안전 룰 준수: `Where-Object`에 명령 호출과 boolean 연산자를 섞을 때는 각 표현식을 괄호로 감싼다. 상태를 바꾸는 작업과 검증은 분리한다.
