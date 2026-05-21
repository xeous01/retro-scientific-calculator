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
- 사용자가 "확인해줘", "에뮬레이터에서 봐줘", "수정 후 빠르게 띄워줘", "APK 올려줘", "최종 확인"처럼 에뮬레이터 확인을 요청하면 기본적으로 **Debug fast loop**를 사용한다: `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment`. 이 모드는 에뮬레이터 Debug run에서만 허용되며, `.__override__` 동기화나 launch 검증이 실패하면 스크립트가 embedded 안정 루프로 1회 fallback한다.
- 안정성 재확인이나 FastDeployment가 부적합한 경우에는 `Deploy-AndCapture.ps1 -Action run -Target emulator` 기본 Embedded 루프를 사용한다. 기본 `DebugDeployMode=Embedded`는 Debug APK에 어셈블리를 포함해 설치/실행하므로 Release AOT/trim 시간을 피하면서 `No assemblies found` 회귀를 막는다.
- 코드 변경 없이 현재 설치된 앱을 다시 전면으로 띄워 화면만 확인할 때는 더 빠른 warm launch를 쓴다: `Deploy-AndCapture.ps1 -Action launch -Target emulator -WarmLaunch`. 이 모드는 앱 프로세스를 `force-stop`하지 않고, 에뮬레이터 `nav3/orientation` 사전 복구도 생략하므로 콜드 스타트나 회전 복구 검증에는 쓰지 않는다.
- 빠른 에뮬레이터 루프가 느려졌을 때는 타임아웃만 늘리지 않는다. 먼저 `last-run.json`과 콘솔의 `deployMode`, `fallbackUsed`, `build/install/sync/launch`, `buildSeconds`, `installSeconds`, `syncSeconds`, `launchSeconds`, `androidTotalTimeMs`, `androidWaitTimeMs`를 보고 느린 단계를 분리한다. FastDeployment의 `syncSeconds`가 계속 크면 `.agent-loop-fastdeploy.sha256` marker가 유지되는지, asset manifest가 매번 바뀌는지 확인한 뒤, 잔류 `MSBuild.dll /nodemode` 또는 `VBCSCompiler.dll` 프로세스가 원인인지 확인한다.
- 캡처에 `System UI isn't responding`가 보이거나 `androidWaitTimeMs`/`launchSeconds`가 반복적으로 15초 이상이면 앱 크래시/앱 ANR로 단정하지 말고 AVD 성능 설정부터 확인한다. `CalcPreview_Pixel6Pro` 기준 검증용 권장값은 `hw.gpu.enabled=yes`, `hw.gpu.mode=host`, `hw.ramSize=3072M` 이상, `vm.heapSize=512M` 이상, `hw.lcd.width=1080`, `hw.lcd.height=2340`, `hw.lcd.density=420` 수준이다. 예전 `1440x3120`/`560dpi`, RAM `1536M`, GPU off 조합은 System UI ANR과 16초 이상 런치를 만들 수 있다. 설정 변경 전 `config.ini`를 백업하고, 변경 후 에뮬레이터를 일반 창모드로 재부팅한 다음 `Deploy-AndCapture.ps1 -Action launch -Target emulator`와 `capture`로 팝업이 사라졌는지 확인한다.
- FastDeployment가 스크립트 내부 fallback 없이 비정상 종료한 경우에는 곧바로 Embedded `run`을 재시도하지 않는다. 특히 `FastDeployment assets missing for ABI ...`, `INSTALL_FAILED_INSUFFICIENT_STORAGE`, 설치 위치 override 실패처럼 빌드/설치/동기화 인프라가 깨진 증상은 안정 루프로 덮지 말고 즉시 멈춰 `last-run.json`, 콘솔 오류, 에뮬레이터 저장공간/빌드 산출물 상태를 진단한다. 사용자가 단순 화면 확인을 요청했더라도 이 경우에는 "확인 실패, 원인은 FastDeployment/설치 인프라"로 보고하고, 필요한 정리(예: stale `obj/bin` 재생성, 에뮬레이터 저장공간 확보, 앱 삭제 후 재설치)는 별도 조치로 수행한다.
- `Deploy-AndCapture.ps1`의 모든 `dotnet build/publish` 호출은 MSBuild 노드 재사용과 공유 컴파일 서버를 끈다: `/nr:false`, `-p:UseSharedCompilation=false`. 에이전트 타임아웃 뒤 남은 MSBuild/VBCSCompiler 프로세스가 다음 실행 속도를 떨어뜨리는 회귀를 막기 위한 필수 옵션이다.
- 모든 APK 설치는 Android incremental install을 끄고 실행한다: `adb install --no-incremental -r <apk>`. Incremental install은 에뮬레이터에서 앱이 표시된 뒤 포커스 이벤트 처리 중 ANR을 만들 수 있으므로, `Deploy-AndCapture.ps1`의 설치 경로는 항상 `--no-incremental`을 포함해야 한다.
- 에뮬레이터에서는 사용자가 "Release", "배포용", "스토어용", "갤럭시 설치용"이라고 명시한 경우에만 Release universal APK를 빌드/설치/실행한다: `Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release`. 단순히 "APK 올려줘", "최종 확인", "에뮬레이터에 설치해서 띄워줘"라고 한 경우에는 위 Debug fast loop를 쓴다. 갤럭시/실기기 설치 요청은 사용자 글로벌 룰대로 Release ARM64 Signed APK를 유지한다.
- 코드가 바뀌지 않았고 기존 APK를 다시 설치/실행만 하면 되는 경우 `-SkipBuild`를 붙여 publish를 생략한다. 예: `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release -SkipBuild`.
- 캡처는 사용자가 화면을 회전 중일 수 있으므로 **기본적으로 회전을 건드리지 않는다**. 양방향 비교가 꼭 필요할 때만 `-Both` 플래그를 사용한다.
- `-Both`는 에뮬레이터의 `user_rotation`/`accelerometer_rotation`을 강제로 바꾸는 고위험 캡처 모드다. 에이전트가 `-Both`를 사용했다면 그 작업의 마지막 상태로 반드시 portrait 기준 interactive 상태를 복구해야 한다. 스크립트는 `-Both` 종료 시 `orientation` 복구를 자동 실행하며, 에이전트는 사용자가 이어서 직접 조작할 세션에서 `-Both`를 반복 사용하지 않는다. 가로 UI 확인은 가능하면 사용자가 에뮬레이터 창에서 직접 회전한 현재 화면을 `capture`로 찍는다.
- 갤럭시(실기기)에서는 회전 강제 자체를 거부한다. 사용자가 폰을 손으로 돌리고 있을 수 있다.

## 1. 디바이스 라우팅

`scripts/agent-loop/Deploy-AndCapture.ps1`이 `adb devices` 출력을 파싱한다. serial이 `emulator-`로 시작하면 emulator, 그 외엔 galaxy(실기기)로 분류.

| Action | 양쪽 다 연결 | 갤럭시만 | 에뮬만 | 0대 |
|---|---|---|---|---|
| `build` | 양쪽 APK 모두 빌드 | Release ARM64 | 에뮬레이터 기본은 Debug 확인 루프. 명시적 Release 요청이면 Release universal | 종료코드 2 |
| `install` / `launch` / `all` | **양쪽 동시 install** (각각 적합한 APK) | 갤럭시만 | 에뮬만. 명시적 Release 요청이 아니면 Debug run 우선 | 종료코드 2 |
| `run` | 에뮬레이터만 사용 | 지원 안 함 | 기본 Debug embedded APK 빌드/설치/실행. 명시 시 Fast Deployment 실험 + embedded fallback | 종료코드 2 |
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
| galaxy (실기기) | Release | `-c Release -p:RuntimeIdentifier=android-arm64 -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false` | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk` |
| emulator | Release (명시적 Release/배포용 확인) | `-c Release -p:UseSharedCompilation=false /nr:false` (universal, x86_64 포함) | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/com.seongji.retroscicalc-Signed.apk` |
| emulator | Debug run 기본값: Embedded (개발 중 UI 확인) | `dotnet build -c Debug -p:EmbedAssembliesIntoApk=true -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false` | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/com.seongji.retroscicalc-Signed.apk` |
| emulator | Debug run 실험: FastDeployment | `dotnet build -c Debug -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false`, 설치 후 `files/.__override__` 동기화, 실패 시 Embedded fallback | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/com.seongji.retroscicalc-Signed.apk` |

에뮬레이터에서 Debug APK를 직접 설치한 뒤 앱이 뜨다가 바로 내려가고 로그에 `No assemblies found in '/data/user/0/com.seongji.retroscicalc/files/.__override__/...'`가 나오면 앱 코드 문제가 아니라 잘못된 설치 방식이다. 개발/에뮬레이터 확인 루프라면 기본 embedded `run`으로 돌아가고, 명시적 Release 확인이라면 Release universal APK로 다시 실행한다:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release
```

세부 사실 검증은 [docs/quality/release-artifacts.md](../quality/release-artifacts.md), [docs/quality/emulator-verification.md](../quality/emulator-verification.md) 참조.

## 3. 캡처 정책

- 기본은 안 찍는다. UI 변경 직후처럼 시각 검증이 필요할 때만 1회.
- 호출: `Deploy-AndCapture.ps1 -Action capture -Label <kebab-case>`
- 양방향 비교가 꼭 필요할 때만 `-Both`. 갤럭시 타깃에서는 무시된다.
- `-Both`는 회전을 강제로 바꾸기 때문에 일반 UI 확인 중 반복 사용하지 않는다. 꼭 사용했다면 스크립트가 자동 복구하더라도 마지막에 `Deploy-AndCapture.ps1 -Action orientation -Target emulator` 또는 `run`/`launch` 루프를 통해 사용자가 마우스로 조작 가능한 정상 portrait 기준 상태인지 확인한다.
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

# 에뮬레이터 기본 확인 / APK 올려줘 / 최종 확인 — Release AOT/trim 생략
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment

# 안정성 재확인이 필요할 때 — Debug embedded
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator

# 코드 변경 없이 현재 설치된 앱을 빠르게 전면으로 띄우기 — force-stop 생략
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action launch -Target emulator -WarmLaunch

# 코드 수정 후 표준 루프 — 연결된 디바이스(들)에 맞춰 빌드/설치/실행
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all

# 에뮬레이터에 Release APK를 올리고 실행 — 사용자가 "Release/배포용/스토어용"이라고 명시한 경우만 사용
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

# portrait + landscape 둘 다 (에뮬만, 회전을 강제로 만지므로 꼭 필요한 증거 캡처에서만 사용)
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Label theme-engineer -Both

# 명시 타깃
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator -Label smoke

# 코드 변경 없이 기존 APK 재설치 — publish 생략
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release -SkipBuild
```

## 6. 실패 시 진단 순서

1. `Deploy-AndCapture.ps1 -Action doctor` 실행 결과를 사용자에게 보여준다.
2. `last-run.json`의 `buildSeconds`, `installSeconds`, `syncSeconds`, `launchSeconds`, `androidTotalTimeMs`, `androidWaitTimeMs`, `fallbackUsed`를 확인해 느린 단계를 먼저 분리한다. FastDeployment `syncSeconds`가 크면 asset manifest cache hit 여부를 먼저 본다.
3. `adb devices` 원시 출력을 첨부한다.
4. 종료 코드 의미: `2`=디바이스 없음/모호, `3`=빌드 실패, `4`=설치 실패, `5`=캡처 실패.
5. 빌드 단계만 비정상적으로 느리면 타임아웃 상향보다 먼저 잔류 `MSBuild.dll /nodemode` 또는 `VBCSCompiler.dll` 프로세스를 확인한다. 단, unrelated `dotnet` 프로세스를 광범위하게 종료하지 않는다.
6. 실행 직후 홈 화면으로 돌아오거나 크래시 다이얼로그가 뜨면 logcat에서 `No assemblies found` / `.__override__` / `SIGABRT`를 먼저 확인한다. 이 패턴이면 Debug Fast Deployment APK를 APK-only 방식으로 설치한 것이므로 `-Configuration Release`로 다시 실행한다.
7. 양쪽 동시 동작 중 한쪽만 실패하면 큰 번호 우선. last-run.json에 양쪽 결과 모두 남는다.

## 7. 시작 성능 최적화 루프

사용자가 에뮬레이터/시작 성능 최적화를 계속 진행하라고 하면, 안전하고 구체적인 개선 후보가 남아 있는데 "남은 개선점"으로만 보고하고 멈추지 않는다. 테스트와 에뮬레이터 검증이 통과하고, 즉시 적용 가능한 저위험 정리가 더 없을 때까지 반복한다.

큰 구조 변경보다 먼저 아래 순서로 확인한다.

1. 첫 화면에 보이지 않는 UI 작업 제거: 히스토리, 코치마크, 설정형 시트, 검색/목록이 큰 보조 화면은 필요할 때 지연 생성한다.
2. 저장 데이터 로드는 첫 화면에 필요한 것과 확장 화면에 필요한 것을 분리한다. 시작 시에는 LCD 미니 히스토리만 갱신하고, 전체 `ExpandedHistory` 컬렉션은 `HIST`를 열 때 채운다.
3. 첫 화면 바인딩은 할당을 줄인다. 예를 들어 미니 히스토리 라벨 3줄은 getter마다 `Split`하지 말고 `MiniHistoryPreview` 변경 시 캐시한다.
4. `App.xaml` 전역 리소스에서 현재 모바일 XAML이 참조하지 않는 구형 스타일 키를 제거한다. 특히 `Classic*`/`Landscape*` 체계로 교체된 뒤 남은 `CalculatorKeyStyle`, `NumberKeyStyle`, `FunctionKeyStyle`, `OperatorKeyStyle`, `AccentKeyStyle`, `ToolPageButtonStyle` 같은 스타일은 되살리지 않는다.
5. 각 최적화에는 회귀 테스트를 추가하거나 갱신한다. 숨겨진 UI가 다시 `MainPage.xaml`에 들어오거나, 확장 컬렉션이 시작 시 채워지거나, 미사용 리소스 키가 돌아오는 것을 테스트로 막는다.

남은 개선점으로 보고해도 되는 경우는 해당 항목이 고위험 구조 변경, 제품 판단이 필요한 UI 변경, 큰 설계 분리, 또는 현재 근거만으로 안전한 패치가 불가능한 경우뿐이다. 그때는 왜 지금 적용하지 않았는지 함께 적는다.

## 8. 글로벌 룰과의 관계

사용자 글로벌 룰의 "갤럭시=Release ARM64 Signed APK 우선, `*-Signed.apk` 정확 경로 보고"는 갤럭시 타깃에서 그대로 유지한다. 에뮬레이터 확인은 기본적으로 Debug fast loop를 사용하고, 사용자가 "Release/배포용/스토어용"이라고 명시한 경우에만 Release universal APK를 사용한다. Debug 다중ABI APK를 Fast Deployment 파일 동기화 없이 APK만 직접 설치하지 않는다. 두 디바이스 동시 install 시 두 *-Signed.apk 경로를 모두 보고한다.

PowerShell 호출 시 사용자 글로벌의 안전 룰 준수: `Where-Object`에 명령 호출과 boolean 연산자를 섞을 때는 각 표현식을 괄호로 감싼다. 상태를 바꾸는 작업과 검증은 분리한다.
