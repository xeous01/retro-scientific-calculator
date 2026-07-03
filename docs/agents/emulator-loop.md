# Agent Emulator/Device Loop — SSOT

이 문서는 Claude Code와 Codex 어느 쪽이 작업하든 **동일하게** 따라야 할 절차다. 양쪽 진입점(`AGENTS.md`, `CLAUDE.md`)이 이 파일을 가리킨다. 이 문서가 바뀌면 두 에이전트의 행동도 같이 바뀐다.

대상 프로젝트: [src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj](../../src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj)
패키지: `com.silverbell.retroscicalc`
Activity: `com.silverbell.retroscicalc/crc641f84ad03e3d4c730.MainActivity`

---

## 0. 절대 규칙

- 계산기 UI 영역/간격/테두리 용어는 [ui-layout-terminology.md](ui-layout-terminology.md)를 따른다. `LCD`, `테두리`, `간격`, `버튼`처럼 모호한 표현은 문서의 `LCD outer frame`, `LCD stroke`, `Button body`, `A gap`, `C gap`, `Column gap` 등으로 구체화한 뒤 분석/수정/보고한다.
- 단일 디바이스/visible 루프의 빌드/설치/실행/앱 종료/앱 삭제/캡처 호출은 [scripts/agent-loop/Deploy-AndCapture.ps1](../../scripts/agent-loop/Deploy-AndCapture.ps1)을 통해서만 한다. Android UI 확인/캡처/분석은 기본적으로 [scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1](../../scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1) 매트릭스 또는 `-Slugs` subset을 사용한다.
- `adb install`, `adb shell`, `adb exec-out`, `aapt dump badging`을 에이전트가 직접 호출해 루프를 흉내내지 않는다. 사용자가 명시적으로 "수동으로 adb …" 같이 요청했을 때만 예외. 매트릭스용 APK 빌드와 스크립트 내부 호출은 이 문서의 절차를 따른다.
- `adb -e` 사용은 금지한다. 이 프로젝트는 매트릭스/visible 루프 중 `emulator-5554`, `emulator-5556`처럼 여러 에뮬레이터가 동시에 떠 있을 수 있으므로 `adb -e shell ...`은 `adb.exe: more than one emulator`를 반복 발생시킨다. 스크립트 내부를 포함한 모든 ADB 호출은 반드시 `-s <serial>`을 사용한다. 자동 캡처/매트릭스 전에는 `adb devices`로 emulator inventory를 먼저 확인한다. `Capture-AndroidDeviceMatrix.ps1`는 무인 매트릭스 lifecycle을 소유하므로 boot 전 기존 emulator serial을 모두 자동 종료한 뒤 대상 AVD를 시작한다. `Deploy-AndCapture.ps1 -Target emulator` 또는 visible 단일 루프는 `-DeviceSerial`이 없을 때 stale `DeviceMatrix_*` AVD를 자동 종료하고, 그래도 일반 visible emulator가 2대 이상이면 임의 선택하지 말고 serial 목록을 보고해 `-DeviceSerial`로 고정한다. 새 ADB 명령을 추가할 때도 `-e`/implicit target을 쓰지 않고 현재 루프가 추적 중인 `$serial`/`-DeviceSerial`을 전달한다.
- 헤드리스 에뮬레이터(`-no-window`)는 **단일 AVD 개발 루프(`Deploy-AndCapture.ps1`)에서는 사용하지 않는다**. 사용자가 마우스로 직접 컨트롤하는 GUI 창을 항상 띄워둔다. 반대로 **무인 매트릭스(`Capture-AndroidDeviceMatrix.ps1`)는 기본 `-no-window`로 부팅**해 사용자 데스크탑을 가리지 않는다. 매트릭스 디버깅이 필요해 GUI를 보고 싶으면 `-Headed` 플래그로 override.
- visible 단일 에뮬레이터 작업(`Deploy-AndCapture.ps1 -Target emulator`)을 수행해야 하는데 `adb devices`에 에뮬레이터가 없으면, 에이전트가 직접 `emulator.exe -avd <AVD> -netdelay none -netspeed full`로 일반 창모드 부팅을 시작한다. 매트릭스 작업은 `Capture-AndroidDeviceMatrix.ps1`가 대상 AVD를 직접 cold-boot한다. **사용자에게 부팅을 떠넘기지 않는다.**
- 에뮬레이터는 사용자가 항상 마우스로 **회전, 이전(Back), 홈(Home), 최근 앱(Recents)** 을 조작할 수 있는 상태여야 한다. 앱 설치/실행/재실행을 수행할 때는 `Deploy-AndCapture.ps1`이 먼저 `nav3` 상태를 적용해 화면 하단에 큰 `△ ○ □` 3-button navigation bar가 보이게 한다. 오른쪽 툴바의 작은 `△ ○ □`만 믿지 않는다.
- 에뮬레이터 회전이 꼬여서 가로/세로가 옆으로 누워 보이거나, 세로 화면이 가로 방향으로 보이면 **회전 잠금 상태를 즉시 풀고 portrait 기준으로 복구**한다. `Deploy-AndCapture.ps1`은 에뮬레이터 `install`/`launch`/`run`/`all` 전에 `nav3`와 함께 `orientation` 복구를 자동 적용한다. 수동 복구가 필요하면 `Deploy-AndCapture.ps1 -Action orientation -Target emulator`를 사용한다. 이 동작은 갤럭시 실기기에는 적용하지 않는다.
- 사용자가 "확인해줘", "에뮬레이터에서 봐줘", "수정 후 봐줘", "최종 확인"처럼 Android UI 확인/캡처/분석을 요청하면 기본적으로 **무인 매트릭스 또는 `-Slugs` subset**을 사용한다. `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment`는 사용자가 visible 에뮬레이터 상호작용, 빠른 재실행, 또는 deploy timing 확인을 명시한 경우의 예외 경로다.
- XAML/dp/레이아웃 계산 변경 직후에는 가능하면 먼저 **Tier 0 무에뮬 레이아웃 스펙 게이트**를 실행한다: `scripts/agent-loop/Verify-LayoutSpec.ps1`. 이 게이트는 `ScaleContext`/`MainViewModel`/`S22UltraSizing`의 기기별 계산값을 `LayoutSpecSnapshot.json`과 비교해 scale/gap/font/stroke/radius 드리프트를 수초 안에 잡는다. 기하 후보를 더 좁혀야 하면 **Layout Oracle v1**을 실행한다: `scripts/agent-loop/Measure-LayoutOracle.ps1 -Slug <slug> -Mode <basic|sci> -Orientation <portrait|landscape>`. Oracle v1 trusted 게이트는 과거 분석 JSON backtest에서 좌표계 잔차가 1.2dp 안으로 확인된 `representativeColumnGapDp`와 `representativeRowGapDp`만 포함한다. `lcdToFirstRowGapDp`, A gap, LCD 가로바, 결과 숫자/ink y 위치, 안티앨리어싱, 그림자, 실제 status/navigation inset, PNG 픽셀 위치는 advisory 또는 Android 캡처 필수로 취급한다. Tier 0/Oracle PASS는 캡처 증거나 최종 ColdMatrix를 대체하지 않는다.
- visible 단일 AVD 안정성 재확인이나 FastDeployment가 부적합한 경우에는 `Deploy-AndCapture.ps1 -Action run -Target emulator` 기본 Embedded 루프를 사용한다. 기본 `DebugDeployMode=Embedded`는 Debug APK에 어셈블리와 에뮬레이터 x86_64 native runtime을 포함해 설치/실행하므로 Release AOT/trim 시간을 피하면서 `No assemblies found` 또는 `libmonosgen-2.0.so not found` 회귀를 막는다.
- 빌드가 필요 없으면 빌드하지 않는다. 사용자가 "에뮬레이터에 올려줘", "폰에 넣어줘", "확인용으로 올려줘"처럼 기존 빌드 산출물을 실행/설치해 확인하려는 요청을 했고, 직전 코드 변경 이후 이미 맞는 ABI의 APK가 만들어져 있으면 새 빌드를 하지 말고 `-SkipBuild`로 그 APK를 재사용한다. "현재 코드로 새로 빌드해서" 또는 코드/리소스 변경 직후 확인이면 빌드한다.
- Free/Pro 변형 설치는 `Deploy-AndCapture.ps1 -Edition Free|Pro`로 구분한다. 기본값은 `Free`이며, Pro 실기기 Release 설치는 기존 Pro ARM64 APK가 있으면 `Deploy-AndCapture.ps1 -Action all -Target galaxy -Configuration Release -Edition Pro -SkipBuild`를 사용한다. Pro 패키지는 `com.silverbell.retroscicalc.pro`, Pro APK 경로는 `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.silverbell.retroscicalc.pro-Signed.apk`다.
- 코드 변경 없이 현재 설치된 앱을 다시 전면으로 띄워 화면만 확인할 때는 더 빠른 warm launch를 쓴다: `Deploy-AndCapture.ps1 -Action launch -Target emulator -WarmLaunch`. 이 모드는 앱 프로세스를 `force-stop`하지 않고, 에뮬레이터 `nav3/orientation` 사전 복구도 생략하므로 콜드 스타트나 회전 복구 검증에는 쓰지 않는다.
- 단일 visible 루프에서 `-Target emulator`를 명시했고 `-DeviceSerial`을 주지 않았으며 emulator가 0대라면 `Deploy-AndCapture.ps1`가 기본 visible AVD `CalcPreview_Pixel6Pro`를 한 번 부팅한다. 이미 1대가 떠 있으면 재사용하고 `last-run.json`에 `emulatorReused=true`, `emulatorBootSeconds=0`을 기록한다. 일반 visible emulator가 2대 이상이면 임의 선택하지 않고 `-DeviceSerial`을 요구한다.
- visible 에뮬레이터 실행 속도 우선순위: ① 이미 설치된 앱 화면만 볼 때 `launch -WarmLaunch`, ② 기존 APK 재설치만 필요하면 `install -SkipBuild`, ③ 코드/리소스가 바뀐 빠른 개발 확인이면 Debug `run -DebugDeployMode FastDeployment`, ④ FastDeployment가 부적합하거나 안정성 재확인이 필요할 때만 Debug Embedded `run`. 에뮬레이터가 이미 떠 있으면 계속 재사용하고, stale snapshot/ANR 반복/명시 요청이 아니면 불필요한 cold boot를 하지 않는다.
- 빠른 에뮬레이터 루프가 느려졌을 때는 타임아웃만 늘리지 않는다. 먼저 `last-run.json`과 콘솔의 `deployMode`, `fallbackUsed`, `build/install/sync/launch`, `buildSeconds`, `installSeconds`, `syncSeconds`, `launchSeconds`, `androidTotalTimeMs`, `androidWaitTimeMs`를 보고 느린 단계를 분리한다. FastDeployment의 `syncSeconds`가 계속 크면 `.agent-loop-fastdeploy.sha256` marker가 유지되는지, asset manifest가 매번 바뀌는지 확인한 뒤, 잔류 `MSBuild.dll /nodemode` 또는 `VBCSCompiler.dll` 프로세스가 원인인지 확인한다.
- 캡처에 `System UI isn't responding`가 보이거나 `androidWaitTimeMs`/`launchSeconds`가 반복적으로 15초 이상이면 앱 크래시/앱 ANR로 단정하지 말고 AVD 성능 설정부터 확인한다. `CalcPreview_Pixel6Pro` 기준 검증용 권장값은 `hw.gpu.enabled=yes`, `hw.gpu.mode=host`, `hw.ramSize=3072M` 이상, `vm.heapSize=512M` 이상, `hw.lcd.width=1080`, `hw.lcd.height=2340`, `hw.lcd.density=420` 수준이다. 예전 `1440x3120`/`560dpi`, RAM `1536M`, GPU off 조합은 System UI ANR과 16초 이상 런치를 만들 수 있다. 설정 변경 전 `config.ini`를 백업하고, 변경 후 에뮬레이터를 일반 창모드로 재부팅한 다음 `Deploy-AndCapture.ps1 -Action launch -Target emulator`와 `capture`로 팝업이 사라졌는지 확인한다.
- AVD config가 정상(RAM 3072M+, GPU host)인데도 `System UI isn't responding` 팝업이 반복되거나 launch가 15초 근처에 머무르면 **AVD 스냅샷이 stale일 가능성이 가장 크다**. 이 경우 에뮬레이터를 `adb -s <serial> emu kill`로 종료한 뒤 `emulator.exe -avd <AVD> -no-snapshot-load -no-boot-anim`으로 cold-boot한다. cold-boot 후에는 system UI가 안정될 때까지 최소 20~25초 추가 대기한 다음 앱을 띄운다. 이 절차는 `CalcPreview_Fold7_6` 같은 Fold class AVD에서 특히 자주 필요하다. cold-boot으로도 launch가 15초를 넘으면 AVD config나 호스트 자원 문제이므로 그때 config.ini를 검토한다.
- `Deploy-AndCapture.ps1`의 FastDeployment 경로는 PowerShell `$ErrorActionPreference='Stop'` 하에서 첫 install 단계의 `run-as` 마커 읽기가 stderr를 내보내며 스크립트를 조기 종료시키는 알려진 회귀가 있다. **앱이 디바이스에 없는 상태에서 FastDeployment를 처음 시도하면** "run-as: unknown package" 또는 "cat: ... No such file or directory" 오류로 멈춘다. 회복 절차: ① `dotnet publish` 또는 `dotnet build`로 `-p:EmbedAssembliesIntoApk=true -p:RuntimeIdentifier=android-x64 -p:AndroidPackageFormat=apk -c Debug` 임베디드 APK를 만들고, ② `adb install --no-incremental -r <apk>`로 수동 설치, ③ 이후부터는 `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment`가 정상 동작한다. 이미 설치된 상태로 마커만 비어 있어 같은 증상이 보이면 마찬가지로 위 임베디드 APK 재설치 1회로 우회한다. 스크립트의 `Action all` 자체는 Debug 모드에서 `EmbedAssembliesIntoApk=true`를 추가하지 않으므로, `Action all -Target emulator`로 생성된 Debug APK는 설치 후 `No assemblies found in '/data/user/0/<pkg>/files/.__override__/<abi>'` 메시지로 즉시 SIGABRT한다. `Action all`은 Release 검증에만 쓰고, Debug 확인은 `Action run` (Embedded 기본) 또는 위 임베디드 publish 우회를 쓴다.
- FastDeployment가 스크립트 내부 fallback 없이 비정상 종료한 경우에는 곧바로 Embedded `run`을 재시도하지 않는다. 특히 `FastDeployment assets missing for ABI ...`, `INSTALL_FAILED_INSUFFICIENT_STORAGE`, 설치 위치 override 실패처럼 빌드/설치/동기화 인프라가 깨진 증상은 안정 루프로 덮지 말고 즉시 멈춰 `last-run.json`, 콘솔 오류, 에뮬레이터 저장공간/빌드 산출물 상태를 진단한다. 사용자가 단순 화면 확인을 요청했더라도 이 경우에는 "확인 실패, 원인은 FastDeployment/설치 인프라"로 보고하고, 필요한 정리(예: stale `obj/bin` 재생성, 에뮬레이터 저장공간 확보, 앱 삭제 후 재설치)는 별도 조치로 수행한다.
- `Deploy-AndCapture.ps1`의 모든 `dotnet build/publish` 호출은 MSBuild 노드 재사용과 공유 컴파일 서버를 끈다: `/nr:false`, `-p:UseSharedCompilation=false`. 에이전트 타임아웃 뒤 남은 MSBuild/VBCSCompiler 프로세스가 다음 실행 속도를 떨어뜨리는 회귀를 막기 위한 필수 옵션이다.
- 모든 APK 설치는 Android incremental install을 끄고 실행한다: `adb install --no-incremental -r <apk>`. Incremental install은 에뮬레이터에서 앱이 표시된 뒤 포커스 이벤트 처리 중 ANR을 만들 수 있으므로, `Deploy-AndCapture.ps1`의 설치 경로는 항상 `--no-incremental`을 포함해야 한다.
- 에뮬레이터 visible 루프에서는 사용자가 "Release", "배포용", "스토어용"이라고 명시한 경우에만 Release universal APK를 빌드/설치/실행한다: `Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release`. 단순 UI 확인은 매트릭스/subset 또는 Debug visible 루프를 쓴다.
- 갤럭시/실기기 설치 요청도 이 프로젝트에서는 빠른 확인이 기본이다. 사용자가 "Release", "배포용", "스토어용", "최종 호환성 확인"이라고 명시하지 않으면 Release ARM64를 새로 만들지 말고 Debug ARM64 embedded APK를 설치한다: `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug`. 이 Debug ARM64 빌드는 `-p:EmbedAssembliesIntoApk=true`를 반드시 포함해야 한다. 누락하면 실기기에서 `No assemblies found in '/data/user/0/com.silverbell.retroscicalc/files/.__override__/arm64-v8a'`로 즉시 종료된다. 기존 Debug ARM64 APK가 있고 코드/리소스가 바뀌지 않았으면 `-SkipBuild`를 붙인다. 단, 에뮬레이터용 `android-x64` Debug APK는 ARM64 갤럭시에 설치할 수 없으므로 그대로 재사용하지 않는다.
- 코드가 바뀌지 않았고 기존 APK를 다시 설치/실행만 하면 되는 경우 `-SkipBuild`를 붙여 publish/build를 생략한다. 예: `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug -SkipBuild`, `Deploy-AndCapture.ps1 -Action install -Target emulator -Configuration Debug -SkipBuild`.
- 캡처는 사용자가 화면을 회전 중일 수 있으므로 **기본적으로 회전을 건드리지 않는다**. 양방향 비교가 꼭 필요할 때만 `-Both` 플래그를 사용한다.
- `-Both`는 `user_rotation`/`accelerometer_rotation`을 임시로 바꾸는 캡처 모드다. 에이전트가 `-Both`를 사용했다면 작업 마지막 상태를 복구해야 한다. 에뮬레이터는 portrait 기준 interactive 상태로 복구하고, 갤럭시 실기기는 캡처 전 회전 설정값을 저장했다가 그대로 복구한다. 사용자가 이어서 직접 조작할 세션에서는 `-Both`를 반복 사용하지 않는다.
- 갤럭시(실기기)에서는 density/해상도 override 변경, 내비게이션 모드 변경, emulator-only fold/unfold 상태 변경을 거부한다. 허용: UI 검증 목적의 세로/가로 전환, 현재 화면 캡처, 앱 내부 버튼 탭(예: SCI/과학 버튼), 앱 내부 화면 상태 변경 후 캡처. 즉 실기기 검증은 "필요한 방향으로 전환 → 현재 화면 캡처 → 필요 시 앱 안 SCI 버튼 탭 → 다시 캡처" 흐름으로 진행한다.
- 매트릭스 AVD 캡처는 실기기 Galaxy 비교와 같은 inset 조건을 만들기 위해 캡처 전 3-button navigation을 적용한다. 아래 제스처 바가 남아 있거나 오른쪽 내비게이션 바/inset이 맞지 않는 캡처는 Galaxy 실기기 비교 증거로 쓰지 않는다.
- 매트릭스는 캡처 전 안정화 게이트를 반드시 통과한다. post-boot/pre-install, post-launch/pre-capture-sequence, pre-capture, pre-recapture 단계에서 `SurfaceFlinger` 응답, ANR focus 부재, 앱 focus 유지(`com.silverbell.retroscicalc`, 캡처 직전 단계)를 3회 연속 확인한다. 이 게이트가 통과되지 않은 상태에서 PNG를 비교 증거로 저장하지 않는다.
- 캡처 PNG에 `System UI isn't responding`, `<앱 이름> isn't responding`, `Application Not Responding` 팝업이 보이면 해당 파일은 즉시 무효다. 스크립트는 오염 PNG를 삭제하고 ANR을 `Wait` 처리한 뒤 같은 라벨로 다시 캡처해야 하며, 에이전트는 그런 PNG를 비교/분석/최종 보고에 사용하지 않는다.

## 1. 디바이스 라우팅

`scripts/agent-loop/Deploy-AndCapture.ps1`이 `adb devices` 출력을 파싱한다. serial이 `emulator-`로 시작하면 emulator, 그 외엔 galaxy(실기기)로 분류.

| Action | 양쪽 다 연결 | 갤럭시만 | 에뮬만 | 0대 |
|---|---|---|---|---|
| `build` | 양쪽 APK 모두 빌드 | Debug ARM64 기본. 명시적 Release 요청이면 Release ARM64 | 에뮬레이터 기본은 Debug 확인 루프. 명시적 Release 요청이면 Release universal | 종료코드 2 |
| `install` / `launch` / `all` | **양쪽 동시 install** (각각 적합한 APK) | Debug ARM64 기본. 명시적 Release 요청이면 Release ARM64 | 에뮬만. 명시적 Release 요청이 아니면 Debug run 우선 | 종료코드 2 |
| `run` | 에뮬레이터만 사용 | 지원 안 함 | 기본 Debug embedded APK 빌드/설치/실행. 명시 시 Fast Deployment 실험 + embedded fallback | 종료코드 2 |
| `stop` | 양쪽 앱 종료 | 갤럭시 앱 종료 | 에뮬레이터 앱 종료 | 종료코드 2 |
| `uninstall` | 양쪽 앱 삭제 | 갤럭시 앱 삭제 | 에뮬레이터 앱 삭제 | 종료코드 2 |
| `packages` | 사용자 설치 패키지 목록 | 갤럭시 패키지 목록 | 에뮬레이터 패키지 목록 | 종료코드 2 |
| `nav3` | 지원 안 함 | 지원 안 함 | 3-button navigation 적용 | 종료코드 2 |
| `orientation` | 지원 안 함 | 지원 안 함 | 자동 회전 잠금 해제 + portrait 기준 복구 | 종료코드 2 |
| `capture` | **에뮬레이터 우선** 1대만 | 갤럭시 (`-Both`는 임시 회전 후 원복) | 에뮬만 | 종료코드 2 |

`-Target emulator|galaxy|both` 명시는 자동 라우팅을 override 한다.

## 2. 빌드 매트릭스

| 디바이스 | 컨피그 | publish 인자 | 산출물 경로 |
|---|---|---|---|
| galaxy (실기기) | Debug 빠른 확인 기본값 | `-c Debug -p:RuntimeIdentifier=android-arm64 -p:EmbedAssembliesIntoApk=true -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false` | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-arm64/com.silverbell.retroscicalc-Signed.apk` |
| galaxy (실기기) | Release (배포/스토어/최종 호환성 확인) | `-c Release -p:RuntimeIdentifier=android-arm64 -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false` | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.silverbell.retroscicalc-Signed.apk` |
| galaxy (실기기) | Pro Release (`-Edition Pro`) | `-c Release -p:RetroSciCalcEdition=Pro -p:RuntimeIdentifier=android-arm64 -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false` | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.silverbell.retroscicalc.pro-Signed.apk` |
| emulator | Release (명시적 Release/배포용 확인) | `-c Release -p:UseSharedCompilation=false /nr:false` (universal, x86_64 포함) | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/com.silverbell.retroscicalc-Signed.apk` |
| emulator | Debug run 기본값: Embedded (개발 중 UI 확인) | `dotnet build -c Debug -p:RuntimeIdentifier=android-x64 -p:EmbedAssembliesIntoApk=true -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false` | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.silverbell.retroscicalc-Signed.apk` |
| emulator | Debug run 실험: FastDeployment | `dotnet build -c Debug -p:RuntimeIdentifier=android-x64 -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false`, 설치 후 `files/.__override__` 동기화, 실패 시 Embedded fallback | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.silverbell.retroscicalc-Signed.apk` |

에뮬레이터에서 Debug APK를 직접 설치한 뒤 앱이 뜨다가 바로 내려가고 로그에 `No assemblies found in '/data/user/0/com.silverbell.retroscicalc/files/.__override__/...'` 또는 `libmonosgen-2.0.so not found`가 나오면 앱 코드 문제가 아니라 잘못된 설치 방식 또는 에뮬레이터 ABI native runtime 누락이다. 개발/에뮬레이터 확인 루프라면 기본 embedded `run`으로 돌아가고, 명시적 Release 확인이라면 Release universal APK로 다시 실행한다:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release
```

세부 사실 검증은 [docs/quality/release-artifacts.md](../quality/release-artifacts.md), [docs/quality/emulator-verification.md](../quality/emulator-verification.md) 참조.

## 3. 캡처 정책

- Android UI 시각 검증은 기본적으로 매트릭스/subset이 캡처, 저장, 리포트를 함께 만든다.
- visible 단일 에뮬레이터 세션에서 사용자가 직접 조작 중인 현재 화면만 찍어야 할 때만 호출: `Deploy-AndCapture.ps1 -Action capture -Label <kebab-case>`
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
      "apk": "src/.../android-arm64/com.silverbell.retroscicalc-Signed.apk",
      "buildExit": 0, "installExit": 0, "launchExit": 0 },
    { "target": "emulator", "serial": "emulator-5554", "configuration": "Release",
      "apk": "src/.../Release/net9.0-android/com.silverbell.retroscicalc-Signed.apk",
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

# visible 에뮬레이터 빠른 재실행 / deploy timing 확인 — UI 분석 기본 경로는 9장 매트릭스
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

# 코드 변경 없이 기존 APK 재설치 — build/publish 생략
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug -SkipBuild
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

이 프로젝트의 로컬 룰은 갤럭시 실기기 빠른 확인에서 글로벌 기본값(Release ARM64 우선)을 덮어쓴다. 사용자가 "Release/배포용/스토어용/최종 호환성 확인"을 명시하지 않으면 갤럭시도 Debug ARM64 embedded `*-Signed.apk`를 우선 설치하고, 기존 APK가 있으면 `-SkipBuild`로 재사용한다. Android UI 확인/캡처/분석은 기본적으로 무인 매트릭스 또는 `-Slugs` subset을 사용한다. visible 에뮬레이터 루프에서 사용자가 "Release/배포용/스토어용"이라고 명시한 경우에만 Release universal APK를 사용한다. Debug APK를 Fast Deployment 파일 동기화 없이 설치할 때는 해당 ABI의 어셈블리를 APK에 embed해야 하며, 그렇지 않으면 `.__override__` missing crash가 난다. 두 디바이스 동시 install 시 두 *-Signed.apk 경로를 모두 보고한다.

PowerShell 호출 시 사용자 글로벌의 안전 룰 준수: `Where-Object`에 명령 호출과 boolean 연산자를 섞을 때는 각 표현식을 괄호로 감싼다. 상태를 바꾸는 작업과 검증은 분리한다.

---

## 9. Android 디바이스 매트릭스 사용법

Android UI 확인/캡처/분석 요청은 기본적으로 이 매트릭스 절차를 따른다. "전체 폰", "모든 포맷", "전 매트릭스"는 일반 기기 전체와 S22 Ultra 현재 코드 비교 캡처를 포함한다. 단, `galaxy_s22_ultra_user`의 **기준 원본 baseline evidence**는 보호 대상이라 일반 수정 루프/전체 매트릭스에서 덮어쓰지 않는다. 사용자가 명시적으로 "S22 기준 원본 갱신", "S22 baseline refresh"처럼 기준 원본 재캡처를 요청한 경우에만 baseline 산출물을 갱신한다.

기존 `Deploy-AndCapture.ps1` 단일 AVD visible 루프는 예외적으로만 사용한다: 사용자가 "창 띄워서 내가 직접 볼게", "앱만 빠르게 재실행", "실기기/갤럭시 설치", "앱 종료/삭제", "패키지 목록"처럼 무인 캡처 리포트가 목적이 아닌 작업을 명시한 경우다.

전체 기종을 매번 돌리며 한꺼번에 고치지 않는다. 기본 개선 루프는 **한 기종을 선택해 그 기종의 지원 상태가 `FAIL 0`이 될 때까지 완성 → S22 current 보호 확인 → 이미 완료한 기종 보호 확인 → 다음 기종으로 이동**이다. 다른 기종을 고치기 위해 S22 current 또는 이미 `FAIL 0`으로 완료한 기종을 악화시키면 그 변경은 실패한 실험으로 보고 되돌린다. 전체 매트릭스는 여러 기종이 각각 `FAIL 0`으로 잠긴 뒤 최종 회귀 확인이나 사용자가 명시적으로 요청한 경우에만 돌린다.

매트릭스는 **중간에 한 모델이 실패해도 멈추지 않는다**. `Capture-AndroidDeviceMatrix.ps1`는 각 AVD를 독립 `try/catch`로 처리하고, 실패한 모델은 runlog에 `status=failed`와 `notes[]`를 기록한 뒤 다음 모델로 계속 진행한다. 에이전트는 중간 실패를 이유로 전체 작업을 임의 중단하지 말고, 끝까지 실행한 뒤 실패 슬러그만 `-Slugs`로 재시도하거나 리포트에서 별도 조치로 남긴다. 단, Android SDK/APK/매니페스트가 없어서 시작 자체가 불가능한 사전조건 오류는 먼저 해결하거나 사용자에게 보고한다.

### 9.0 요청어 → 매트릭스 범위

| 사용자 표현 | 실행 범위 |
|---|---|
| "전체 폰", "모든 포맷", "전 매트릭스", "9개 폰 다" | 일반 기기 전체 + S22 Ultra 현재 코드 비교 캡처. baseline 원본은 덮어쓰지 않음 |
| "갤럭시 S22 Ultra", "SM-S908N", "사용자 울트라 기준" 확인 | S22 현재 코드 비교 캡처를 찍고 기존 baseline과 비교한다. baseline 원본은 덮어쓰지 않음 |
| "S22 기준 원본 갱신", "S22 baseline refresh" | 명시 갱신일 때만 baseline evidence 갱신 |
| "갤럭시 S22", "Pixel 7a", "작은 일반 폰" | `-Slugs pixel_7a_compact` |
| "갤럭시 S24", "Pixel 8", "일반 플래그쉽" | `-Slugs pixel_8_standard` |
| "S24 Ultra", "S25 Ultra", "큰 고밀도 폰" | `-Slugs samsung_s24_ultra_dense` |
| "긴 폰", "21:9" | `-Slugs xperia_1v_long_21x9` |
| "Flip 커버", "정사각 커버 화면", "Z Flip 접었을 때" | **미지원/실행 금지**. 앱 실행·캡처하지 않고 report에 `unsupported_by_policy`로 기록 |
| "Flip 펼친 화면" | 펼친 일반 폰 버킷으로만 검증. 커버 화면은 제외 |
| "Fold 접은 화면", "Fold 외부" | `-Slugs zfold7_outer_narrow`, portrait 세로 계산기 단일 화면만. landscape 가로는 미지원/skip |
| "Fold 펼친 화면", "Fold 내부" | `-Slugs zfold7_inner_split`, portrait 세로 계산기 단일 화면만. landscape 가로는 미지원/skip |
| "태블릿", "Galaxy Tab" | `-Slugs tab_s9_tablet` |

### 9.1 9 dp 버킷 매트릭스 (대표 폰 매핑)

레이아웃 결정 요소는 OEM 브랜드가 아니라 **dp 치수와 폼팩터**. 같은 dp 폭/높이를 가진 Pixel 8과 Galaxy S24는 본 앱 레이아웃에서 동일. 9개 대표 dp 버킷으로 현역 안드로이드 폰 대부분을 커버.

| 슬러그 | LCD 버킷 | 해상도(px) | dpi | dp (Portrait) | 대표 폰 라인업 | 검증 의도 |
|---|---|---|---|---|---|---|
| `lowend_compact` | Small | 720×1600 | 320 | 360×800 | Xiaomi Redmi 9 / Galaxy A03~A04 / Realme C30 | 저가/구형 보급폰. LCD 208dp + 키패드가 좁은 화면에 들어가는지. |
| `pixel_7a_compact` | Compact Standard | 1080×2400 | 480 | 360×800 | Pixel 7a / OnePlus Nord 3 / Galaxy S22 | 한 손 그립 폰. 고밀도지만 dp는 small과 같다. |
| `pixel_8_standard` | Standard | 1080×2400 | 420 | 411×914 | Pixel 8 / Galaxy S24 / Xiaomi 14 / OnePlus 12 | 메인스트림 플래그쉽. |
| `galaxy_s22_ultra_user` | User device anchor | 1080×2316 | 420 | 411×882 | SM-S908N / 사용자 Galaxy S22 Ultra 현재 density | 실제 연결 폰 기준. `pixel_8_standard`보다 32dp 낮아 세로 압축 회귀를 잡는다. |
| `samsung_s24_ultra_dense` | Tall (dense) | 1440×3120 | 505 | 456×988 | Galaxy S24/S25 Ultra | 고밀도 대형 플래그쉽. dpi가 변칙적이지만 dp가 크다. |
| `xperia_1v_long_21x9` | Tall | 1080×2520 | 420 | 411×960 | Sony Xperia 1 V / Motorola Edge 50 Pro | 21:9 시네마 비율 롱 폰. LCD 위/아래 여백. |
| `zflip6_cover_square` | Unsupported cover | 720×748 | 305 | 378×392 | Galaxy Z Flip cover | **실행 금지**. 접힌 커버 화면은 앱 지원 대상이 아니다. report에는 `unsupported_by_policy`만 기록. |
| `zfold7_outer_narrow` | Fold outer portrait-only | 968×2376 | 411 | 376×924 | Galaxy Z Fold 외부 | portrait 세로만 지원. landscape 가로는 미지원, 히스토리 split 금지. |
| `zfold7_inner_split` | Fold inner portrait-only | 1968×2184 | 374 | 842×934 | Galaxy Z Fold 펼침 내부 | portrait 세로만 지원. landscape 가로는 미지원, 히스토리 split 금지. |
| `tab_s9_tablet` | Tablet scaled calculator | 1600×2560 | 274 | 934×1495 | Galaxy Tab S9 / Pixel Tablet / Xiaomi Pad 6 | 계산기 단일 화면. Fold/Tablet이라는 이유로 히스토리 split을 만들지 않는다. |

**한계**:
- SDK skin은 generic — Samsung One UI, Xiaomi MIUI, ColorOS 같은 OEM 외관/베젤은 재현되지 않음. dp 치수만 일치. 매트릭스는 **레이아웃 회귀 검증** 목적이며 OEM 외관 검증은 별도.
- ABI는 x86_64 emulator — 실기기는 ARM64. native 코드 실행 환경은 다름. 실기기 빠른 확인은 Debug ARM64 embedded APK를 쓰고, 사용자가 배포/스토어/최종 호환성 확인을 명시한 경우에만 Release ARM64 APK와 갤럭시 30분 검증 스킬을 쓴다.
- API 36 Google APIs Play Store 시스템 이미지만 사용.
- **`zflip6_cover_square` 정사각 근접 화면(378×392dp)** 은 미지원이다. 접힌 Z Flip cover에서는 앱을 실행하지 않는다.
- **Fold landscape는 미지원**이다. Fold 외부/내부는 화면을 돌려도 landscape 대응 대상으로 보지 않는다. 매트릭스/리포트는 landscape를 `unsupported_by_policy`로 기록하고 portrait 세로만 검증한다.
- **Fold/Tablet split layout 금지**. 펼친 Fold나 태블릿에서도 계산기 + 히스토리 2패널을 보여주지 않는다. 모든 지원 화면은 계산기 단일 화면을 S22 Ultra 기준으로 스케일한다.
- **S22 Ultra baseline 산출물 보호 + 현재 코드 비교 캡처 필수**. 기준 원본 baseline PNG/meta/uidump/runlog는 기본 읽기 전용으로 취급한다. 하지만 전체 사이즈 수정 루프에서는 S22 Ultra 현재 코드 캡처를 별도 산출물로 찍어야 한다. 그래야 S22 기준이 깨졌는지 사용자가 직접 볼 수 있다. 즉 "baseline을 덮어쓰기"는 금지지만, "current-code S22 comparison capture"는 필수다.
- **"동일/픽셀 동일/no-op/identical" 주장 시 픽셀 diff 강제**. 두 PNG가 같다고 말하기 전에 반드시 [scripts/agent-loop/Compare-PngPair.ps1](../../scripts/agent-loop/Compare-PngPair.ps1)로 숫자 비교를 돌리고 결과 JSON을 보고에 포함한다. 눈으로 훑어서 판단하는 것은 금지. `diffPercent > 0`이면 "동일"이라는 단어를 쓰지 않고, "픽셀 N개 (X%) 다름. 큰 차이는 [위치/요소]에 있음" 형식으로 보고한다. 환경 차이(상태바 시계 등)를 제외하고 싶을 때만 `-Tolerance` 매개변수로 한도를 명시하고, 사용된 값도 보고에 포함한다. baseline 검증, 단계 2~6 회귀 확인, "이 변경이 시각 no-op이다" 같은 주장이 여기에 해당한다.
- **`Overall: PASS`는 최종 승인 아님**. 매트릭스 analyzer의 `PASS`는 구현된 숫자 게이트가 통과했다는 뜻일 뿐이다. 사용자에게 "완료/최종 승인/문제없음"으로 보고하기 전에는 원본 해상도 PNG를 직접 열어 시각 검사를 해야 한다. 특히 `lowend_compact`, `galaxy_s22_ultra_user`, `zfold7_outer_narrow`, `zfold7_inner_split`, `tab_s9_tablet`은 지원되는 모든 캡처 모드/방향을 필수로 본다. 버튼 라벨은 shadow가 아니라 버튼 본체 안에 완전히 들어와야 하며, `SCI/DEG/HIST/MEMO/SET`, memory/function/numeric/operator/`=` 라벨 중 하나라도 잘리면 `A/C gap`과 자동 숫자 게이트가 `PASS`여도 해당 캡처는 `FAIL`이다.
- **PNG는 최종 세트만 남김**. 매트릭스 재시도나 subset 반복으로 같은 날짜 evidence 폴더에 중간 PNG가 쌓이면, 최종 보고 전에 최신 `android-device-matrix-runlog.json`에 기록된 PNG만 남기고 이전 PNG는 삭제한다. 삭제 기준은 파일명 timestamp 추정이 아니라 runlog의 `portraitBasic`, `portraitSci`, `landscapeBasic`, `landscapeSci` 경로다. `*.meta.json`, `*-uidump.xml`, `android-device-matrix-analysis.*`, `android-device-matrix-report.md`, `android-device-matrix-runlog.json`은 기본 보존한다. 사용자가 특정 이전 PNG 보존을 명시한 경우에만 예외로 둔다.

### 9.2 사전 조건

- AVD 9개가 `e:\workspace\TEST\.android-device-matrix\` 아래 생성돼 있어야 한다. 없으면 먼저 한 번 생성:
  ```powershell
  pwsh -NoProfile -File .\scripts\agent-loop\Create-AndroidDeviceMatrix.ps1
  ```
  Idempotent. 기존 AVD가 있으면 `config.ini`만 patch한다.
- AVD 스펙은 [scripts/agent-loop/android-device-matrix.json](../../scripts/agent-loop/android-device-matrix.json) 매니페스트가 단일 진실. Fold/태블릿/고밀도(`samsung_s24_ultra_dense`, `zfold7_outer_narrow`, `zfold7_inner_split`, `tab_s9_tablet`)는 `ramMb=4096`, `heapMb=768`, `ncore=6`. 나머지 Compact는 `ramMb=3072`, `heapMb=512`, `ncore=4`. 매니페스트가 바뀌면 [Patch-AvdConfigs.ps1](../../scripts/agent-loop/Patch-AvdConfigs.ps1)로 기존 AVD에 반영.

### 9.3 APK 빌드

매트릭스는 self-contained Debug APK를 사용한다(에뮬레이터 x86_64 동일성 + `.__override__` 동기화 의존 없음). 코드 변경 후 또는 APK가 없으면:

```powershell
dotnet publish src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj `
  -f net9.0-android -c Debug `
  -p:RuntimeIdentifier=android-x64 -p:EmbedAssembliesIntoApk=true `
  -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false --nologo
```

산출물: `src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.silverbell.retroscicalc-Signed.apk`.

### 9.4 전 매트릭스 실행 (지원 정책 적용)

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1
```

S22 Ultra 기준 원본을 의도적으로 갱신할 때만 별도 baseline refresh 절차를 사용한다. 일반 검증용 S22 현재 코드 캡처는 baseline과 다른 파일명/폴더로 저장하며, 매트릭스 스크립트는 baseline 폴더를 덮어쓰지 않는다:

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -Slugs galaxy_s22_ultra_user
```

각 AVD는 지원 정책을 먼저 적용한다. 일반 폰은 portrait/landscape Basic/SCI+를 캡처한다. `zflip6_cover_square`는 앱을 실행하지 않고 `unsupported_by_policy`로 남긴다. Fold outer/inner는 landscape를 캡처하지 않고 portrait Basic/SCI+만 검증한다. 예상 시간은 지원 대상 수와 skip 정책에 따라 달라진다.

### 9.4.1 매트릭스 시간 SLA와 boot stall 처리

- 전체 매트릭스 목표 시간은 30~50분이다. cold boot 기반 전체 매트릭스가 이를 넘으면 runlog의 단계별 timing(`boot`, `adbOnline`, `sysBootCompleted`, `surfaceFlingerReady`, `install`, `launch`, `capture_*`, `meta_*`, `kill`)으로 병목을 분리한다.
- 단일 모델이 10분을 넘기면 `timing_warn_10min`, 20분을 넘기면 `timing_warn_20min`, 30분을 넘기면 `timing_sla_failed`로 기록한다. 30분 이상 걸린 모델은 정상 evidence로 묻지 말고 별도 병목으로 보고한다.
- AVD boot/connect 단계가 10분 안에 `adbOnline`까지 가지 못하면 해당 모델을 `failed`로 기록하고 다음 모델로 넘어간다. 한 모델 boot stall이 전체 매트릭스를 30분 이상 잡아먹게 두면 안 된다.
- `adb emu avd name` 같은 emulator-console 호출은 반드시 짧은 timeout으로 감싼다. 이 호출이 무기한 대기하면 runlog stage도 남지 않고 전체 매트릭스가 멈춘다.
- 매트릭스 timeout이나 부모 프로세스 종료 후뿐 아니라 **각 row 시작 전에도** `DeviceMatrix_*` headless `emulator.exe`/`qemu-system-x86_64-headless.exe` raw process를 확인한다. 2026-06-04 검증에서 `adb emu kill` 뒤 다음 row 시작 시 이전 row의 `qemu-system-x86_64-headless.exe`가 2개씩 반복 잔류했고, 이를 정리하지 않으면 다음 boot/connect가 stale transport에 걸릴 수 있었다. 남아 있으면 해당 `DeviceMatrix_*` 프로세스만 종료하고, 일반 visible emulator는 임의로 죽이지 않는다.
- boot/connect loop는 `adb devices` 자체도 timeout wrapper로 감싸고, runlog의 `bootHeartbeats[]`에 `adbDevicesTimedOut`, `adbRows.state(device/offline)`, `matrixProcessCount`, `reason`을 남긴다. `offline` transport가 반복되면 `adb reconnect offline`을 1회 수행하고, 그래도 `adbOnline`에 도달하지 못하면 raw process inventory를 남긴 뒤 해당 row를 실패 처리한다.
- `INSTALL_FAILED_INSUFFICIENT_STORAGE`는 boot/connect 문제가 아니라 AVD userdata 상태 문제다. 이 경우 해당 AVD의 `userdata-qemu.img.qcow2` 크기와 data partition 상태를 확인하고, storage full이 확정된 slug만 userdata overlay를 삭제한 뒤 `-Slugs <slug>`로 재시도한다. storage full이 아닌 AVD를 습관적으로 wipe하지 않는다.

### 9.4.2 FastMatrix 개발 루프

`-FastMatrix`는 캡처 수를 줄이는 옵션이 아니다. 모든 지원 기기는 기존과 같이 `portraitBasic`, `portraitSci`, `landscapeBasic`, `landscapeSci` 4상태를 캡처한다. Fold처럼 landscape가 정책상 미지원인 기기만 기존처럼 `unsupported_by_policy`로 skip한다.

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -FastMatrix -Slugs pixel_7a_compact
```

FastMatrix에서도 각 AVD에는 현재 Debug x64 APK를 설치한다. `installSkipped`는 기본 `false`이며, runlog에는 `matrixMode=FastMatrix`, `apkHash`, row별 `reusedAvd`, `keptAlive`를 기록한다. "모든 AVD에 최종 앱이 올라가야 한다"는 조건을 위해 APK hash가 같더라도 install skip을 기본으로 쓰지 않는다.

속도 개선 대상은 boot/kill/reuse 비용이다. 같은 slug의 AVD가 이미 정상 실행 중이면 재사용할 수 있고, 단일 slug FastMatrix가 성공하면 다음 같은 slug 실행을 위해 emulator를 keep-alive로 둘 수 있다. 반대로 full/multi-slug FastMatrix는 여러 AVD를 동시에 남기지 않는 순차 안전 모드가 기본이다. 15개 AVD를 keep-alive로 쌓으면 호스트 RAM 압박과 SystemUI ANR 가능성이 커지므로, runlog에 `fast_matrix_multi_slug_keepalive_disabled` note를 남기고 row 사이에서는 기존처럼 정리한다.

FastMatrix 결과는 개발 중 빠른 반복 확인용이다. 최종 릴리즈 증거, baseline 갱신, 또는 이전 실행 상태 오염 가능성을 완전히 배제해야 하는 판단은 기존 cold matrix(`-FastMatrix` 없음)를 사용한다.

백그라운드 실행 (사용자가 다른 작업 동시 진행 시):

```powershell
# Claude/Codex bash 도구의 run_in_background=true 옵션 사용.
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 2>&1 | tee .agent-loop\matrix-2026-05-23.log
```

**헤드리스가 기본**: 매트릭스는 `-no-window`로 부팅돼 사용자 데스크탑에 emulator GUI 창을 띄우지 않는다. screencap은 정상 동작(Android 내부 frame buffer에서 가져옴 → 캡처 품질·내용 동일). 사용자가 매트릭스가 도는 동안 다른 작업을 자유롭게 할 수 있다. 디버깅 목적으로 부팅 진행을 화면으로 보고 싶을 때만 `-Headed` 플래그:

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -Headed
```

### 9.5 일부 모델만 실행/재실행

특정 슬러그만 재시도하려면 `-Slugs` 필터를 쓴다. 쉼표 구분 단일 문자열 가능. 기존 runlog와 자동 merge.

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 `
  -Slugs samsung_s24_ultra_dense,zfold7_outer_narrow
```

특정 폰 기준 요청도 이 방식을 쓴다. 예를 들어 "갤럭시 S22 기준으로 봐줘"는:

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 `
  -Slugs pixel_7a_compact
```

### 9.6 이전 캡처 전체 삭제 후 새로 받기

사용자가 "이전 거 다 지우고 다시" 요청 시. 산출물 4종 + 리포트 md를 같이 삭제하고 매트릭스 재실행:

```powershell
rm -Force docs\quality\ui-evidence\<YYYY-MM-DD>\*.png `
          docs\quality\ui-evidence\<YYYY-MM-DD>\*.meta.json `
          docs\quality\ui-evidence\<YYYY-MM-DD>\*-uidump.xml `
          docs\quality\ui-evidence\<YYYY-MM-DD>\android-device-matrix-runlog.json `
          docs\quality\ui-evidence\<YYYY-MM-DD>\android-device-matrix-report.md
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1
```

### 9.7 산출물 위치

`docs\quality\ui-evidence\<YYYY-MM-DD>\` 아래:

- `device-<slug>-basic-<HHMMSS>-portrait.png` / `-landscape.png` — Basic 모드 캡처. 미지원 방향은 생성하지 않는다.
- `device-<slug>-sci-<HHMMSS>-portrait.png` / `-landscape.png` — SCI+ 모드 캡처. 미지원 방향은 생성하지 않는다.
- `device-<slug>-{basic|sci}-{portrait|landscape}-uidump.xml` — uiautomator UI 트리
- `device-<slug>-{basic|sci}-{portrait|landscape}.meta.json` — DisplayPanel/key 픽셀/dp 정보
- `android-device-matrix-runlog.json` — 모델별 status, 캡처 경로, 부팅/캡처 시간, dump 호출 카운트 등
- `android-device-matrix-report.md` — Claude가 작성하는 시각 검증 리포트 (아래)
- `fail-list-<YYYY-MM-DD>.md` — `fail-list-2026-06-02.md` 형식의 FAIL 캡처 클러스터 요약 리포트

### 9.8 리포트 자동 작성 의무

매트릭스 실행이 끝나면 사용자가 별도 요청하지 않아도 **Claude/Codex는 항상** `android-device-matrix-report.md`와 `fail-list-<YYYY-MM-DD>.md`를 작성한다. 두 리포트 모두 한글로 작성한다.

`android-device-matrix-report.md`에 포함할 항목:

- 매트릭스 표: 모델 × 지원 캡처 verdict. 지원하지 않는 폼팩터/방향은 실패가 아니라 `unsupported_by_policy`로 별도 표시한다.
- SCI/SCI+ 구분: SCI+ 캡처에 추가 함수 키가 실제로 표시되는지 시각 검증.
- 핵심 fit 검증: LCD 가독성, 키패드 4행 모두 표시, 잘림/숨김/중첩 0.
- **정성 룰 위반 PNG 점검 (숫자 게이트로 안 잡힘, 반드시 직접 확인)**:
  - Fold/Tablet split 부활: `zfold7_outer_narrow`/`zfold7_inner_split`/`tab_s9_tablet` PNG에 `HIST`/`MEMO` 등 오른쪽 보조 패널이 보이면 즉시 `FAIL`로 표기한다. 숫자 게이트가 PASS여도 split이 보이면 PASS로 묶지 않는다.
  - 라운드/테두리 등방성: 계산기 외곽/LCD/버튼 라운드가 타원으로 찌그러져 보이거나, 같은 모델 안에서 가로 stroke와 세로 stroke 굵기가 다르면 `FAIL`.
  - 같은 가로 캡처 안에서 `=` 외 모든 버튼 높이 일치 (`SCI`/`DEG`/`HIST`/`MEMO`/`SET` 포함). 한 줄만 키 높이가 다르면 `FAIL`.
  - 이 점검은 분석 스크립트가 자동 잡지 못한다. `android-device-matrix-report.md`를 작성할 때 사람/LLM이 PNG를 직접 본 결과를 verdict에 반영해야 한다.
- runlog에서 추출한 안정성 메트릭: 모델별 부팅 시간, 캡처 시간, **uiautomator dump 호출 카운트(AVD당 7회 이하 목표)**.
- 이전 매트릭스(가능하면 직전 날짜)와 비교한 변화 (Phase 진행 시).
- 기존 Galaxy S22 Ultra baseline 대비 각 지원 캡처의 `scaleX`, `scaleY`, shell/LCD/key 비율 편차. 이 비교를 위해 S22 기준 증거를 새로 캡처하지 않는다.
- 다음 액션 권장 (commit할 핵심 캡처, 별도 작업 필요 항목 등).

`fail-list-<YYYY-MM-DD>.md`는 [docs/quality/ui-evidence/2026-06-02/fail-list-2026-06-02.md](../quality/ui-evidence/2026-06-02/fail-list-2026-06-02.md)의 형식을 따른다. 목적은 사용자가 "현재 최종 문제점"을 바로 볼 수 있게 하는 것이다.

필수 구성:

- 제목: `매트릭스 FAIL 캡처 목록 — <YYYY-MM-DD>`
- 대상 evidence 경로, 출처(`android-device-matrix-analysis.md` / `android-device-matrix-runlog.json`), 캡처 코드/APK hash 또는 커밋, 최종 게이트 집계(`PASS/WARN/FAIL/UNSUPPORTED`, Overall).
- FAIL 총평: 신규 회귀인지, 기존 백로그 클러스터인지, 실행 인프라 실패인지 구분한다. 알 수 없으면 "신규/기존 여부 미확정"이라고 쓴다.
- FAIL 클러스터별 섹션: 예) `LCD 결과 텍스트 패딩`, `큰화면 columnGap/rowGap`, `legacy_mdpi`, `zfold_outer LCD 내부 세로위치`. 클러스터명은 실제 분석 결과에 맞게 바꾼다.
- 각 클러스터에는 `# / PNG / 현상` 표를 두고, PNG 파일명 링크와 사람이 이해할 수 있는 현상을 먼저 적는다. 예: "LCD 가로바와 결과 숫자가 S22 기준보다 아래쪽으로 치우침", "결과 숫자가 글자 영역 안에서 위/아래 여백 없이 꽉 참", "버튼 좌우 간격이 S22 기준보다 넓음". 대표 증상에는 `resultTextPad`, `columnGapOverKeyWidth`, `lcdResultTop`, `bounds`, `metric`, `drift` 같은 내부 용어를 쓰지 않는다. 수치가 필요하면 "결과 글자 영역 안쪽 여백 0dp", "버튼 좌우 간격 11.1% 차이"처럼 쉬운 용어로 쓰고, 내부 metric 이름은 상세 표나 괄호 안에만 병기한다.
- 마지막에 클러스터 요약 표와 절대 evidence 경로를 둔다.
- `unsupported_by_policy`는 FAIL로 세지 않고 별도 참고로만 쓴다.
- FAIL이 0건이어도 파일을 만들고, 제목/집계/`FAIL 캡처 없음`/evidence 경로를 남긴다.

매트릭스 실행 후에는 [scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1](../../scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1) 숫자 게이트도 실행한다. 산출물:

- `android-device-matrix-analysis.json`
- `android-device-matrix-analysis.md`

숫자 게이트 verdict는 최소 심각도다. 이후 LLM/사람 시각 검토가 더 심각하게 올릴 수는 있지만, `FAIL`/`WARN`을 `OK`로 낮춰 말하면 안 된다.

### 9.8.0 한국어 라벨 통일 (자동)

baseline은 한국어로 캡처돼 있어 라벨이 `기록`/`메모`/`설정`이다. AVD system image는 `ro.product.locale=en-US`로 빌드돼 시스템 UI를 ko-KR로 바꿀 수 없지만, **앱 단위 locale**은 Android 13+ LocaleManager API로 강제 가능하다. `Capture-AndroidDeviceMatrix.ps1`은 APK 설치 직후 다음 명령을 자동 호출한다:

```
adb shell "cmd locale set-app-locales com.silverbell.retroscicalc --user current --locales ko-KR"
```

이 설정은 persist되므로 한 번 호출 후 emulator 재부팅에도 유지된다(wipe-data 시 사라짐). 매트릭스 흐름에서는 매 AVD마다 install 직후 한 번 호출되어 모든 캡처가 한국어 라벨로 통일된다.

emulator의 system UI(시계, Play Store 아이콘 등)는 여전히 영어로 보이지만, 우리 앱이 한국어로 그려지므로 baseline과의 시각 비교에서 라벨 차이 문제는 없다.

### 9.8.1 baseline 비율 편차 게이트 (필수)

전체 사이즈 검증에서는 `Analyze-AndroidDeviceMatrix.ps1`에 `-BaselineRatiosPath docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json`을 같이 넘긴다. 이 옵션이 주어지면 capture별로 LCD/key/gap의 **무차원 비율**을 baseline과 비교해 다음 verdict를 합산한다:

- **PASS** ≤ 3% 편차
- **WARN** ≤ 7% 편차
- **FAIL**  > 7% 편차

비교 메트릭: `lcdWidthRatio`, `lcdHeightRatio`, `keyWidthRatio`, `keyHeightRatio`, `columnGapOverKeyWidth`, `rowGapOverKeyHeight`, `topAOverBottomA`, `lcdToFirstOverRowGap` (모두 무차원, density/해상도 무관). `lcdToFirstOverRowGap`은 `LCD→첫 행` gap이 버튼 행 사이 `C gap`과 같은지 확인하는 게이트다.

**columnGap/rowGap 절대허용오차(2026-06-01 도입):** baseline 간격이 3~4dp로 작아, 실기기↔에뮬레이터 서브픽셀 렌더/측정차(~0.3~0.5dp)만으로도 7% 임계를 넘겨 false-FAIL이 난다(작은 분모 효과). 그래서 `columnGapOverKeyWidth`/`rowGapOverKeyHeight`는 **절대 간격 편차(dp) = |현재비율 − 기준비율| × 현재 키 크기(dp)**가 `GapAbsToleranceDp`(기본 0.6dp) 이내이면 PASS로 내린다. 진짜 divergence(예: 큰 화면에서 키가 거대해져 gap/key가 무너지는 경우)는 절대 편차가 수 dp라 그대로 FAIL로 남는다. 게이트는 이때 "편차 X%이나 절대 간격차 Y dp ≤ 0.6dp(서브픽셀 측정차) → PASS"를 명시 기록해 무결성을 유지한다(눈대중 하향이 아니라 측정 기반).

**topAOverBottomA(상/하 A) 대칭 절대허용오차(2026-06-02 도입):** S22 셸 padding은 사방 균일(`new Thickness(value)`)이라 상/하/좌/우 A gap의 **설계 목표는 대칭(topAOverBottomA = 1.0)**이다. 그런데 프레임↔내용물 여유가 홀수 px이면 정수 픽셀로 정확히 반(예: 23.5px)을 못 그려 24/23으로 갈리고, 이 ±1px 반올림이 **밀도마다 독립적으로** 비율 편차로 나타난다(저밀도일수록 같은 1px가 큰 비율 편차로 증폭 — 예: legacy_mdpi 160dpi에서 topAOverBottomA 10~11% FAIL). baseline을 대칭(1.0)으로 잡으면 모든 기종의 피할 수 없는 ±1px가 편차로 잡히므로, `topAOverBottomA`는 **절대 A 편차(dp) = |현재비율 − 기준비율| × 현재 하단 A(dp)**가 `AGapAbsToleranceDp`(기본 1.2dp) 이내이면 정수-px 반올림으로 보고 PASS로 내린다. 진짜 비대칭(수 dp, 레이아웃 버그로 키패드/LCD가 실제로 치우친 경우)은 절대 편차가 커서 FAIL로 남는다. 게이트는 "편차 X%이나 상/하 A 절대차 Y dp ≤ 1.2dp(정수-px 반올림) → PASS"를 명시 기록한다. **주의:** 이 톨러런스는 "대칭 설계 + 픽셀 반올림"을 전제로 한 것이지, 비대칭 디자인을 정당화하는 게 아니다. S22 baseline 자체는 프레임 여유를 짝수 px로 스냅(`MainPage.xaml.cs` `ApplyShellPaddings`)해 24/24 대칭으로 캡처한다.

이 게이트가 도입된 이유: 해상도가 다른 기종(S22 1080×2316 vs lowend 720×1600 등)의 "비례 스케일 디자인 동일성"을 SSIM 같은 픽셀 구조 유사도로 검증하면 의도된 `scaleX≠scaleY`를 "다른 사진"으로 잡아서 의미 없는 숫자만 나온다. 픽셀이 아니라 메트릭 단위로 비교하는 것이 유일한 의미 있는 방법이다. SSIM 폐기 경위는 [docs/quality/ui-evidence/2026-05-29/ssim-baseline-rollout.md](../quality/ui-evidence/2026-05-29/ssim-baseline-rollout.md) 참조.

baseline 비율은 baseline PNG/XML이 갱신될 때만 [scripts/agent-loop/Calculate-BaselineRatios.ps1](../../scripts/agent-loop/Calculate-BaselineRatios.ps1)로 다시 추출한다. baseline PNG와 ratios.json이 어긋나면 게이트 전체가 잘못된 기준으로 돈다.

단일 capture를 빠르게 검토하려면 [scripts/agent-loop/Compare-LayoutRatio.ps1](../../scripts/agent-loop/Compare-LayoutRatio.ps1)을 쓴다 (수동 호출용).

### 9.8.2 계산기 영역 시각 비교 (scale 필수)

전체 사이즈 검증 마지막 단계에서는 매트릭스 분석의 숫자 게이트와 별도로 **계산기 영역만 잘라낸 두 PNG를 같은 크기로 직접 비교**한다. 숫자 게이트가 잡지 못하는 시각적 어긋남(LCD 창 크기, 키 비율, 색·텍스처 등)을 사람이 잡는 단계다.

`Analyze-AndroidDeviceMatrix.ps1`에 `-BaselineRatiosPath`를 주면 분석 끝에 [scripts/agent-loop/Extract-CalcUpscalePair.ps1](../../scripts/agent-loop/Extract-CalcUpscalePair.ps1)을 자동 호출해 다음을 생성한다:

- `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/calconly/baseline-<mode>-<orientation>-calconly.png` — baseline 원본 전체화면에서 계산기 영역만 crop한 고정 기준 파생물
- `docs/quality/ui-evidence/<date>/device-<slug>-<mode>-<orientation>-<HHmmss>-scale.png` — 이번 Android 캡처 PNG에서 계산기 영역을 잘라 baseline calconly와 같은 크기로 바로 scale한 비교 이미지
- `docs/quality/ui-evidence/<date>/baseline-scale-manifest.json` — 원본 PNG, baseline calconly 기준 경로, scaleX/scaleY, 생성 파일명을 기록한 manifest

새 evidence에서는 `upscale-pairs/`, `*-current-calconly.png`, `*-current-upscaled.png`를 만들지 않는다. 기준 이미지는 baseline 폴더의 `calconly/`에 고정하고, evidence 날짜 폴더에는 원본 Android 캡처 PNG와 `*-scale.png`만 둔다. 최신 파일명에는 `current`, 의미 없는 `baseline`, `canvas`를 넣지 않는다. Canvas/Skia 전환은 폐기됐으므로 새 `SKCanvasView` 캡처/scale 산출물을 만들지 않는다. 분석기가 참조하는 파일과 사람이 보는 파일은 같은 실제 파일 하나여야 하며 별도 alias를 만들지 않는다. 같은 디자인의 비례 스케일이면 baseline 폴더의 `baseline-*-calconly.png`와 evidence 폴더의 `*-scale.png`가 시각적으로 거의 같아야 한다. 어긋난 부분(예: LCD 창 크기, 버튼 색·radius·gap)을 눈으로 확인한 결과는 `android-device-matrix-report.md` 또는 `fail-list-YYYY-MM-DD.md`에 슬러그별로 기록한다.

LocaleManager 자동 통일(9.8.0)로 라벨이 한국어로 통일되므로, baseline과 비교 시 텍스트가 같은 언어로 그려져 시각 비교 효율이 좋다.

### 9.9 회전 / orientation 주의

일반 폰 매트릭스는 portrait → landscape 순으로 회전한다. Fold outer/inner는 landscape 미지원이므로 portrait만 검증한다. `zflip6_cover_square`는 앱 실행 자체를 하지 않는다. 매트릭스가 끝난 직후 사용자가 에뮬레이터로 단일 AVD 작업을 이어가려 하면 회전이 자유로운 상태인지 한 번 확인한다. 필요하면 `Deploy-AndCapture.ps1 -Action orientation -Target emulator`로 명시 복구.

### 9.10 본 매트릭스 절차 우회 금지

- `adb install` 직접 호출, `emulator -avd` 직접 실행, `adb shell input tap` 직접 호출로 매트릭스를 흉내내지 않는다. 무인 가드(install retry, ANR 30s 대기, dump cap)가 모두 빠진다.
- AVD `config.ini` 직접 편집 금지. [Patch-AvdConfigs.ps1](../../scripts/agent-loop/Patch-AvdConfigs.ps1)을 통해서만 변경. `.bak` 자동 백업되고 `-DryRun`/`-Restore`로 검증 가능.
- 매트릭스 실행 중 사용자가 ANR 스크린샷을 보내거나 진행 정지를 보고하면, 즉시 매트릭스 kill이나 'Wait' 탭이나 에뮬레이터 강제 재시작 같은 외부 개입을 하지 않는다. 먼저 매트릭스 로그를 tail로 확인해 어느 단계인지 본다. 무인 가드가 자동 복구 중일 수 있다. 30초 추가 대기 권유 후, 그래도 진행 안 되면 사용자에게 보고하고 결정을 받는다.

---

## 10. 무인 매트릭스 ANR 회귀 방지

`Capture-AndroidDeviceMatrix.ps1`은 다음 가드를 내장한다. 가드를 우회/약화시키는 임시 패치는 금지한다.

### 10.1 uiautomator dump 호출 간격 캡 (8초)

- 같은 serial에 대한 uiautomator dump 호출은 헬퍼 `Get-UiDump`가 8초 미만 간격이면 캐시된 XML을 그대로 반환한다.
- AVD당 dump 호출 7회 이하가 목표. 매트릭스 runlog의 `dumpCalls` 필드로 확인.
- 이유: dump 1회가 1~3초 CPU 점유. 고밀도 AVD에서 dump를 반복하면 SystemUI 스레드를 starvation 상태로 몰아 ANR을 재유발하는 feedback loop가 생긴다. 과거(2026-05-23 1차 매트릭스) AVD당 15~20회 dump가 4/9 AVD launch 실패를 만들었다.

### 10.2 System UI ANR 처리: 30초 대기 우선, 'Wait' 탭은 마지막

- ANR 다이얼로그('System UI isn't responding', 'Application Not Responding') 감지 시 헬퍼 `Handle-SystemUiAnr`이 **먼저 30초 sleep**한다. 이 동안 dump/탭/dismiss 호출을 일절 하지 않는다. SystemUI 스레드가 백로그를 해소할 시간을 준다.
- 30초 후에도 ANR이면 그제서야 'Wait' 탭을 시도한다. 'Wait' 탭은 SystemUI ANR 다이얼로그를 5초 grace로 미루는 것일 뿐 스레드 안정화를 보장하지 않으므로 **마지막 수단**으로만 쓴다.
- 최대 2 라운드 (총 60초 대기 + 최대 2회 탭). 그래도 안 풀리면 매트릭스가 해당 AVD를 failed로 기록하고 다음으로 넘어간다.

### 10.3 install 전 SurfaceFlinger 검증

- `sys.boot_completed=1` 이후에도 SurfaceFlinger(SystemUI 렌더 파이프라인)가 GLES 초기화를 못 끝낸 상태로 진입하면 install 도중 System UI가 ANR한다.
- 가드: `dumpsys SurfaceFlinger` 출력에 `GLES:` 라인이 나올 때까지 최대 20초 폴링. 통과 후 5초 추가 settle. 통과 못 해도 추가 20초 대기 후 강행.
- `dumpsys SurfaceFlinger`는 uiautomator dump가 아니므로 8초 캡과 무관, 부담 없음.

### 10.4 AVD 메모리/CPU 스펙

- Fold/태블릿/고밀도(short edge ≥ 1400px 또는 density ≥ 500dpi) AVD: `hw.ramSize=4096M`, `vm.heapSize=768M`, `hw.cpu.ncore=6` **필수**.

---

## 11. Galaxy S22 Ultra 기준 non-uniform 스케일 / 숫자 게이트

Galaxy S22 Ultra 사용자 기기 프로필(`galaxy_s22_ultra_user`, SM-S908N, 1080×2316px / 420dpi)을 **절대 기준 원본**으로 삼는다. 최초 확정 커밋은 `fef64ce fix(mobile): lock Galaxy S22 Ultra layout baseline`이며, 그 이후 baseline은 사용자가 명시 갱신을 요청할 때마다 [docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/](../quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/)의 파일을 덮어쓰는 방식으로 갱신된다(새 datestamp 폴더를 만들지 않는다 — 디렉터리명의 `2026-05-25`는 폴더 식별자일 뿐이며 현재 잠금 시점은 `git log -- docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/<파일>`로 확인한다). 4개 지원 화면:

- S22 Ultra portrait Basic
- S22 Ultra landscape Basic
- S22 Ultra portrait SCI+
- S22 Ultra landscape SCI+

**S22 Ultra 기준 화면은 절대 건드리지 않는다.** Android 전체 사이즈 대응 작업 중 S22 Ultra의 shell, LCD, 버튼, 간격, 폰트, 테두리, system inset 기준값이 달라지면 회귀다. S22 Ultra에서는 `scaleX=1`, `scaleY=1`로 보존되어야 한다.

**S22 current no-op 보호 룰:** baseline 폴더만 읽기 전용으로 두는 것이 아니라, 현재 코드로 캡처한 `galaxy_s22_ultra_user` 4슬롯도 보호 게이트다. 다른 기종의 LCD 내부 y 위치, gap, 폰트, radius를 맞추기 위해 S22 current의 VisualState 또는 기준 dp 값을 바꾸지 않는다. 특히 `DisplayGlass.Padding`, `LcdResultLabel.TranslationY`, `LcdContent` row 정의처럼 S22 4슬롯을 `FAIL 0 / WARN 4` 상태로 복구한 LCD y 경로는 보호값이다. 이 보호값을 제거/변경하거나 S22 subset 결과가 기존 보호 상태보다 나빠지면 해당 변경은 실패한 실험으로 취급하고 되돌린다. 타기종 보정은 S22 외 조건/분기로 분리해 적용하고, 구현 순서는 항상 `S22 subset 유지 확인 → 대표 실패 기종 subset 확인 → 전체 matrix`다.

다른 Android 버킷은 S22 Ultra 기준 화면을 하나의 PNG처럼 보고, 화면 가로/세로에 각각 맞춰 독립 변형한다. 단, "PNG처럼"은 **영역/배치의 비율 변형**을 뜻한다. 선 굵기와 글자 glyph까지 가로로 찌그러뜨리라는 뜻이 아니다:

- `scaleX = currentSupportedContentWidth / s22UltraBaselineContentWidth`
- `scaleY = currentSupportedContentHeight / s22UltraBaselineContentHeight`
- X 좌표, 영역 width, 좌우 padding, column gap은 `scaleX`를 따른다.
- Y 좌표, 영역 height, 상하 padding, row gap, 버튼 높이는 `scaleY`를 따른다.
- **강한 A/C gap 룰은 자동 게이트다.** LCD 기준은 안쪽 유리 영역이나 `Lcd_Result` 텍스트 bounds가 아니라 LCD 외곽 패널/테두리다. 버튼 기준은 shadow가 아니라 실제 버튼 본체 bounds다. `Top A gap`과 `Bottom A gap`은 프레임 여백 대칭으로 맞춘다. 모든 지원 방향/모드에서 `LCD 외곽 하단 → 첫 버튼 행 본체 상단` gap은 버튼 row 사이와 같은 `C gap`으로 본다. 따라서 `LCD-to-first-row C gap`과 `Row C gap`은 S22 baseline의 해당 row gap에 `scaleY`를 곱한 값이어야 하고, 같은 행의 column gap은 S22 baseline의 해당 column gap에 `scaleX`를 곱한 값이어야 한다. 이 값들은 `Analyze-AndroidDeviceMatrix.ps1` 리포트에 기록하고 허용 오차를 넘으면 `WARN`/`FAIL`로 올린다. 눈대중이나 PNG만 보고 이 게이트를 `PASS`로 낮추지 않는다.
- **박스는 X/Y로 늘리고, 선은 `min(scaleX, scaleY)`로 등방 스케일한다.** Z Fold/Tablet처럼 화면이 좌우로 넓어져도 LCD/버튼 영역은 X/Y 비율대로 넓어지지만, 계산기 라운드 외곽 테두리 굵기, LCD 테두리 굵기, 버튼 테두리 굵기, divider/BoxView 선 굵기는 S22 기준값에 `scaleUniform = min(scaleX, scaleY)`를 곱한 등방성 두께를 따른다. 선 굵기에 `scaleX`와 `scaleY`를 따로 적용해 가로선/세로선이 서로 달라지면 안 된다. shadow/radius 시각 굵기와 텍스트 glyph의 수평 너비는 `scaleX`나 `scaleY`로 따로 늘어나면 안 된다. 어떤 경우에도 같은 모델 안에서 계산기 라운드 외곽 테두리, LCD 창 테두리, 버튼 테두리는 각각 가로선 굵기와 세로선 굵기가 같아야 하며, 계산기 외곽/LCD 창/버튼의 라운드 형상도 X/Y 한쪽으로 찌그러지면 안 된다.
- 폰트 크기는 해당 텍스트가 들어가는 LCD/버튼/toolbar 컨트롤의 스케일된 크기에 비례해 증감해야 한다. LCD 결과/수식 폰트는 LCD 결과/수식 영역 높이 비율을 따르고, 버튼/toolbar/scientific key 폰트는 해당 버튼 행 높이 비율을 따른다. 일반적인 경우 이는 `baselineFontSize * scaleY`와 같지만, 행 높이를 별도로 산출한 화면에서는 실제 행 높이 비율을 기준으로 한다. **결과 창의 `Lcd_Result` 폰트는 상하폭/결과 영역 높이가 좁아질 때만 줄이고, 좌우 폭이 좁다는 이유만으로 줄이지 않는다.** 좌우 폭 차이는 컨테이너 폭, 좌우 padding, 표시 문자열 처리로 흡수한다. 글자 자체의 가로 폭은 폰트 원형을 유지하고, 컨테이너 폭 증가로 여유를 흡수한다.
- **Tab S9/tablet landscape LCD 폰트 보호 룰:** `tab_s9_tablet` 가로모드에서는 사용자가 확인한 것처럼 S22 일반 비례보다 LCD 입력/수식 숫자와 결과 숫자를 더 크게 풀 수 있다. 단 이 완화는 `ScaleX > 1.5 && ScaleY > 1.5` 같은 tablet landscape 전용 조건으로 S22 current를 건드리지 않아야 한다. LCD 오른쪽 위 status strip의 `DEG`/`M` 글자는 같은 확대 배율을 그대로 타면 하단이 잘릴 수 있으므로 `LcdStatusFontSize` 계열은 입력/수식(`LcdExpressionFontSize`)과 분리해 별도 scale/clamp로 맞춘다. 결과 숫자 행을 키우기 위해 `LcdContent` landscape row weight를 바꿀 때는 `lcdResultTopOverLcdHeight`가 S22 기준에서 1px 이상 나빠질 수 있으므로, Tab S9 subset에서 `ratio=FAIL`이 나면 실패한 실험으로 되돌린다. 검증은 `Verify-LayoutSpec.ps1` → Debug x64 APK hash 확인 → `tab_s9_tablet -FastMatrix` 원본 PNG에서 `DEG` 하단 잘림 확인 → S22 subset 보호 확인 순서로 한다.
- **결과 폰트 크기와 결과 숫자 수직 위치를 혼동하지 않는다.** `lcdInkHeightRatio`는 사용자에게 보이는 화면 기준이 아니라 내부 **결과 숫자 크기 보조값**이다. 대표 증상이나 결론에 "점유율", "글자 영역 안에서 차지함" 같은 표현을 쓰지 않는다. 결과 숫자가 크다/작다라고 말하려면 자동 검수 또는 에이전트가 baseline PNG와 current PNG의 같은 문자열/같은 숫자 모양에서 실제 픽셀 글자 높이를 비교한 결과를 내야 한다. 그 측정값이 없으면 크기 단정은 하지 말고 LCD 가로바/결과 숫자 위치 문제로만 설명한다.
- **`LcdDivider`는 사용자 리포트에서 LCD 가로바라고 부른다.** 검출은 결과 숫자 바로 위의 내부 가로바를 잡는다. LCD 안에는 미니히스토리/컨테이너 경계처럼 전체 폭에 가까운 얇은 선이 여러 개 있을 수 있다. 자동 분석이나 수동 판정에서 "가장 긴 얇은 선"을 LCD 가로바로 잡으면 안 된다. 후보가 여러 개면 결과 숫자 영역보다 위에 있으면서 결과 숫자 영역 좌우 폭과 가장 잘 맞고, 결과 숫자 영역에 가장 가까운 얇은 선을 LCD 가로바로 본다. 원본 PNG에서 보이는 실제 LCD 가로바와 XML 분석값이 다르면 XML 후보 선택 오류로 보고 재측정한다.
- **LCD 내부 위치성 게이트는 1px가 최소 단위다.** LCD 가로바, 결과 숫자 상단/하단/중심, 미니 히스토리 줄, LCD 내부 행 경계처럼 S22 기준과 수직 위치를 비교하는 기준은 current 좌표를 S22 baseline 크기 또는 current native scale 기준으로 환산한 뒤 1px 단위로 판정한다. 수정 후보를 정할 때는 목표 방향으로 1px 이동했을 때의 오차와 반대 방향으로 1px 이동했을 때의 오차를 함께 계산한다. 반대 방향 1px 이동이 오차를 더 키우고 현재/이전 위치가 가장 작은 오차라면 더 이동하지 않는다. 반대로 목표 방향 1px 이동이 baseline 오차를 줄일 수 있으면 `PASS`가 아니라 `WARN`/`FAIL` 후보로 본다. 위치성 게이트의 `PASS`는 "넓은 허용오차 안"이 아니라 "1px 격자에서 더 가까운 정수 위치 후보가 없음"을 뜻해야 한다.
- **결과 글자 영역 안쪽 여백과 실제 LCD 유리창 여백을 혼동하지 않는다.** analyzer의 `lcdMinInkPaddingDp`/`resultBoundsInkPaddingDp`는 사용자 리포트에서 "결과 글자 영역 안쪽 여백"이라고 부른다. 뜻은 결과 숫자를 담는 글자 영역 안에서 숫자 획이 영역 위/아래 경계까지 얼마나 떨어져 있는지다. 이 값이 `0dp`여도 원본 PNG에서 LCD 유리창 하단 여백이 보이면 "LCD 하단 패딩 0" 또는 "LCD 하단에 붙음"이라고 보고하지 않는다. 그런 경우는 결과 글자 영역이 타이트하거나 LCD 가로바/결과 숫자가 S22 기준보다 위쪽/아래쪽으로 치우친 문제로 분류하고, 상세 근거에는 결과 숫자 영역 시작 위치, LCD 가로바 중심 위치, 결과 숫자 상단/하단/중심 1px 위치성 값을 사용한다.
- 텍스트가 들어가는 버튼/LCD/toolbar 컨테이너의 width와 좌우 padding은 `scaleX`를 따른다. 가로 방향 차이는 컨테이너 폭으로 흡수한다.
- 텍스트 자체를 가로로 늘리는 `ScaleX > 1`은 금지다. 부모 render transform 때문에 글자가 가로로 늘어나는 구조도 금지다. 임시로 부모 transform을 피할 수 없을 때만 텍스트에 역보정 `ScaleX = 1 / parentScaleX`를 적용할 수 있고, 최종 목표는 부모 render scale 제거다.
- `Border.StrokeThickness`, `Button.BorderWidth`, 계산기 라운드 외곽 border 두께, LCD outer/inner border 두께, 버튼 border 두께, separator `BoxView.HeightRequest`/`WidthRequest` 등 시각 선 굵기는 S22 기준값에 `scaleUniform = min(scaleX, scaleY)`를 곱한다. `scaleX`와 `scaleY`를 따로 곱하지 않으며, 계산기 라운드 외곽 테두리, LCD 창 테두리, 버튼 테두리는 같은 모델 안에서 각각 가로/세로 stroke가 동일한 등방성 두께여야 한다. 계산기 외곽, LCD 창, 버튼의 corner radius/round shape도 S22 기준값에 `scaleUniform`을 곱한 단일 값을 써야 하며, X/Y가 다른 타원형 라운드는 실패다.
- **계산기 외곽 셸 ↔ LCD 외곽 테두리 사이 frame band inset(셸 `Padding`)도 테두리류로 취급해 `scaleUniform = min(scaleX, scaleY)`로 등방 스케일한다.** 고정 dp inset이면 작은 기기에서 frame 띠가 비례적으로 두꺼워 보이고, `scaleX`/`scaleY`로 따로 스케일하면 비정사각 기기에서 가로 inset ≠ 세로 inset(비등방)이 된다. 가로 inset = 세로 inset(등방)이어야 하며 자동 게이트 `lcdInsetLeftOverTopInset ≈ 1.0`으로 검증한다. 단 LCD 글래스 내부 텍스트 padding(`DisplayInnerPadding`)은 결과 텍스트 여백이라 이 규칙에서 제외한다. `ViewModel`은 `Microsoft.Maui.Thickness`를 못 쓰므로(테스트 net9.0 빌드) 셸/베젤 `Padding`은 code-behind `ApplyShellPaddings()`에서 `new Thickness(dp × ScaleUniform)`로 적용한다.
- 작은 화면에서 읽을 수 없거나 좁은 폭 때문에 버튼/toolbar/scientific key 라벨이 잘리는 경우에는 font clamp를 둘 수 있다. clamp는 clipping 방지용 예외이며, 기본 폰트를 고정 크기로 유지하는 대신 쓰면 안 된다. clamp가 발생하면 report에 기록하고, S22 Ultra에서는 clamp가 발생하면 안 된다. 단, `Lcd_Result` 결과 폰트는 좌우 폭 부족만으로 clamp하지 않는다. 결과 폰트를 줄이는 조건은 결과 영역의 상하폭/높이 부족이다.
- 화면을 꽉 채우는 것이 우선이다. uniform scale처럼 남는 여백을 허용하는 방향으로 바꾸지 않는다.
- 같은 모델의 같은 가로 캡처 안에서는 `=` 버튼을 제외한 모든 버튼의 수직 높이가 같아야 한다. 모델 간 버튼 높이 차이는 정상이며, S22 기준 `scaleY` 결과로 달라질 수 있다. `SCI/DEG/HIST/MEMO/SET`, 함수키, 메모리키, 숫자키, 연산자키는 모두 이 동일 높이 규칙에 포함한다.
- **메모리 행(MR/M+/M-/MC)도 별도 사이즈 슬롯으로 관리하지 않는다.** 메모리 4버튼은 `KeypadGrid`의 첫 번째 행으로 들어가서 `*` 분배로 다른 키패드 행과 자동 동일 높이가 된다. `PortraitMemoryRowHeightDp` 같은 메모리 전용 dp 상수, `PortraitMemoryPanel` 같은 별도 Grid, 메모리 Grid에 `HeightRequest`를 직접 강제하는 setter는 금지(2026-05-26 `bef5541` 리팩토링에서 제거됨). 단계 2.1에서 같은 함정에 빠진 적이 있다 — 부모 `RowDefinitions`가 이미 슬롯 높이를 강제하는 위에 자식 Grid에도 `HeightRequest`를 박으면 자식 Button(`VerticalOptions=Fill` 기본)의 측정/배치가 미세하게 어긋나 픽셀 diff가 깨진다. 새 dp 상수를 추가하기 전에 "그 dp가 다른 키패드 행과 같은 비율로 자동 흡수되는 게 더 맞지 않은지" 먼저 자문한다.
- radius/shadow처럼 X/Y를 따로 적용하면 찌그러지는 값은 S22 기준값에 `scaleUniform = min(scaleX, scaleY)`을 곱한다. `scaleX`나 `scaleY`를 따로 적용해 radius/shadow의 시각 굵기를 비등방으로 키우지 않는다. 계산기 외곽, LCD 창, 버튼 radius는 가로/세로가 같은 단일 값이어야 하며, 타원형 라운드로 찌그러져 보이면 실패다.

폼팩터 지원 정책:

- Z Flip 접힘 cover(`zflip6_cover_square`)에서는 앱을 실행하지 않는다. 캡처/분석/report는 `unsupported_by_policy`.
- Z Flip 펼침은 일반 폰 버킷으로만 대응한다.
- Z Fold outer/inner는 landscape를 대응하지 않는다. 매트릭스에서 landscape는 `unsupported_by_policy`.
- Z Fold outer/inner portrait는 계산기 단일 화면만 보여준다. `계산기 + 히스토리` 2패널 split은 금지한다.
- Tablet도 Fold라는 이유로 히스토리 split을 만들지 않는다. 지원 대상 화면은 S22 Ultra 기준 계산기 단일 화면을 non-uniform scale한다.

금지:

- S22 Ultra 기준을 맞춘 뒤 다른 사이즈 때문에 S22 Ultra 값을 재조정하는 것.
- 다른 디바이스에서 LCD만 키우거나 버튼만 줄이는 식의 독립 튜닝.
- 폰트를 고정 크기로 두어 LCD/버튼 크기 변화 대비 비례 증감에서 빠뜨리는 것.
- `Lcd_Result` 결과 폰트를 좌우 폭 부족만으로 줄이는 것. 결과 폰트 축소는 상하폭/결과 영역 높이 부족에만 허용한다.
- 폰트에 평균 scale 또는 uniform scale을 기본 적용해 해당 LCD/버튼 행 높이 비례 원칙을 흐리는 것.
- Fold/Tablet에서 부모 `ScaleX`/`ScaleY` 또는 두께/radius 계산식으로 계산기 라운드 외곽 테두리, LCD 테두리, 버튼 테두리, divider 선, 계산기 외곽/LCD 창/버튼 라운드 형상, shadow/radius 시각 굵기, 텍스트 glyph를 X/Y 따로 늘리는 것. 테두리와 divider 선 굵기는 반드시 `scaleUniform = min(scaleX, scaleY)` 기준이다.
- 같은 모델 안에서 계산기 라운드 외곽 테두리, LCD 창 테두리, 버튼 테두리의 가로선과 세로선 굵기가 다르게 보이는 것.
- 계산기 외곽, LCD 창, 버튼 corner radius/round shape가 X/Y 한쪽으로 늘어나 타원형처럼 찌그러져 보이는 것.
- 전역 텍스트 `ScaleX > 1` transform을 적용해 글자 폭, bounds/터치/시각 위치를 어긋나게 만드는 것.
- landscape에서 `SCI/DEG/HIST/MEMO/SET` 같은 toolbar 버튼만 낮고 숫자/기능 버튼이 더 높은 식으로 같은 화면 내부 버튼 높이가 달라지는 것. `=` 버튼만 예외다.
- S22를 전혀 캡처하지 않아 현재 코드가 S22 기준을 깨뜨렸는지 사용자가 확인할 수 없게 만드는 것. 금지되는 것은 baseline 덮어쓰기이지 current comparison capture가 아니다.
- Fold/Tablet에서 히스토리 패널을 자동 표시하는 split 레이아웃 부활.
- Z Flip cover에서 앱을 억지로 실행하거나 “실패”로 취급하는 것. 이것은 미지원이다.
- uniform scale을 기본값으로 바꾸는 것. 이 프로젝트의 Android 전체 사이즈 정책은 **non-uniform scale**이다.

분석은 2단계다:

1. 스크립트가 숫자로 먼저 판정한다: `Analyze-AndroidDeviceMatrix.ps1`
2. LLM/사람은 스크린샷을 보고 설명과 우선순위를 붙인다.

LLM/사람 시각 검토는 숫자 판정을 낮출 수 없다. 즉 `android-device-matrix-analysis.md`에서 `FAIL` 또는 `WARN`이면 최종 설명에서 "문제없음", "OK", "통과"라고 쓰지 않는다.

숫자 게이트:

| 게이트 | WARN | FAIL |
|---|---|---|
| LCD result text clipping | 결과 글자 상하 여백 `< 4dp` 또는 result 영역 높이의 `> 80%` 사용 | 결과 글자 상하 여백 `< 2dp` 또는 result 영역 높이의 `> 90%` 사용 |
| landscape 버튼 높이 균일성 | 같은 캡처 안에서 `=` 제외 버튼 height 편차 2~4dp | 같은 캡처 안에서 `=` 제외 버튼 height 편차 `> 4dp` |
| 버튼 겹침 | - | key overlap (실제 겹침) |
| SCI+ 표시 | - | SCI+ 캡처에서 과학 키가 충분히 보이지 않음 |
| 결과 수직 중앙 정렬 (vcenter) | `gapTop`(가로바 하단 → 결과 폰트 상부)과 `gapBottom`(콤마 맨아래 → 보이는 글래스 창 안쪽 하단) 차이 `> 1.5dp` | 차이 `> 3.5dp` |
| 결과 하단 잘림 (bottomClip) | 결과 ink가 결과 글자 영역 하단 경계에 닿음(여유 0px, 경계 행 col 소수) | 경계 행(B−1)에서 플랫하게 끝나는 col이 임계 이상(420dpi 기준 8, density 비례) — 콤마 꼬리/글리프 잘림 |
| M=↔미니 히스토리 충돌 (memHist overlap) | 같은 행 범위에서 가로 간격 `< 4dp` (근접) | `Lcd_MemoryIndicator`와 `Lcd_MiniHistory` bounds가 양 축 1px 초과 교차 (텍스트 충돌) |
| 스트레스 증거 (stressEvidence) | - | runlog가 `stressMemoryHistory=true`인데 캡처 uidump에 `M=` 표시가 없음 (시드 유실 오염 캡처) |
| 콤마 꼬리 존재 (commaTail) | 숫자 하단 아래 꼬리 길이 `< 7px@420dpi`(density 비례) — 일부 잘림 의심 | 꼬리 길이 `< 4px@420dpi` — 콤마가 점으로 보임. **잘린 ink가 중앙에 오면 vcenter PASS, 절단선이 라벨 경계 밖이면 bottomClip PASS가 되는 맹점을 막는 시각 무결성 게이트**(2026-06-11 xperia 사례) |

> vcenter 기준 하단은 uidump의 LCD 외곽 프레임 bounds 하단이 아니라 **PNG 픽셀로 잰 보이는 글래스 창 안쪽 하단**(`Get-GlassInnerBottom`)이다. 외곽 프레임 하단을 쓰면 글래스 아래 프레임 밴드 두께만큼 결과가 하부로 치우친 상태를 PASS로 잘못 판정한다. 결과 위치 ratio 4개(`lcdResultTopOverLcdHeight`/InkTop/InkBottom/InkCenter)는 S22-baseline ratio 게이트에서 제외되었고 자기일관 vcenter 게이트가 이를 대체한다(divider/mini-history 위치 비교는 유지).
>
> **vcenter는 잘린 ink로도 PASS가 날 수 있다**(잘린 box를 중앙에 두면 수치가 맞아 보임). 따라서 bottomClip 게이트(`Test-ResultBottomClip`)가 별도로 결과 글자 영역 마지막 행의 플랫 컷을 검사한다. 정상 콤마 꼬리는 테이퍼로 끝난다(S22 실기기 baseline: 끝 행 2~4 cols). 결과 라벨 Padding은 code-behind `ApplyLcdResultPadding`(상하 대칭, `ResultVerticalPaddingRatio`)가 양 방향 단독 소유하며, VSM `Label.Padding` setter를 다시 넣으면 code-behind를 덮어써 잘림이 재발한다(2026-06-10 회귀).
>
> **MAX 스트레스 시드(`-StressMemoryHistory`)**: 메모리는 `999999999` 입력 후 `M-`로 시드해 `M=-999,999,999`(14자)를 만든다 — `FormatMemoryIndicatorValue`가 포맷 12자 초과 시 7유효숫자로 축약하므로 12자 포맷(음수)이 표시 가능 최장이다. 미니 히스토리는 9자리 덧셈 3건(`999999999+999999999` 등)으로 행당 정확히 35자(콤마 포함 결과, wrap 없는 단일 행 최장)를 3행 채운다. 10자리 덧셈은 38자가 되어 2행 wrap되므로 쓰지 않는다(2026-06-11 실측). 시드 성공은 3중으로 강제한다: ① 캡처 스크립트 게이트는 함수의 마지막 출력값을 `-ne $true`로 엄격 비교, ② 캡처 직후 디바이스에서 `M=` 텍스트 재확인, ③ analyzer `stressEvidence` 게이트. 2026-06-11에 게이트 우회로 시드 없는 캡처가 `status=ok`로 남은 사고의 재발 방지책이다.

> 2026-05-25 정책 변경: S22 Ultra baseline이 디자인의 단일 진실로 확정되었으므로 Material Design 절대 임계(키 width/height ≥ 44dp/48dp, 키 간격 ≥ 2dp/4dp)는 더 이상 FAIL/WARN 게이트가 아니다. 다른 디바이스는 baseline × ScaleY 비례가 정답이며, 절대 dp 값이 baseline보다 작아도 비례만 맞으면 OK다. 분석기는 `minWidthDp`/`minHeightDp`/`minGapDp`를 리포트에 계속 기록하지만 판정에는 쓰지 않는다.

스케일 게이트:

| 게이트 | WARN | FAIL |
|---|---|---|
| S22 Ultra baseline drift | 주요 bounds가 baseline 대비 허용 오차를 넘을 조짐 | `galaxy_s22_ultra_user`에서 shell/LCD/key 기준값 변경 |
| non-uniform ratio consistency | shell/LCD/key 비율 편차가 작은 범위 초과 | 한 요소만 기준 대비 독립적으로 커지거나 줄어듦 |
| A/C gap consistency | `Top A`/`Bottom A`가 프레임 여백 대칭에서 벗어나거나, `LCD 외곽 → 첫 버튼 행` C gap과 row/column gap이 S22 기준 `scaleY`/`scaleX`에서 벗어남 | LCD 안쪽 유리가 아니라 외곽 패널 기준, 버튼 shadow가 아니라 본체 bounds 기준 |
| unsupported policy | report 표기가 누락됨 | Flip cover 실행, Fold landscape 실행, Fold/Tablet split 부활 |
| font scaling | 일부 텍스트 clamp가 발생했지만 잘림 없음 | S22 Ultra 폰트 drift, 작은 화면 읽기 불가, 버튼/LCD 텍스트 clipping |
| LCD internal y-position | 1px 격자에서 더 가까운 baseline-scaled 후보가 있는데도 current 위치가 유지됨 | `LcdDivider`, `Lcd_Result` ink top/bottom/center, mini history row가 baseline 대비 1px 이상 개선 가능한 방향으로 벗어났는데 `PASS` 처리됨 |
| border/glyph distortion | Fold/Tablet에서 선 굵기나 glyph 폭이 약간 달라 보임 | 계산기 라운드 외곽/LCD/버튼 테두리와 divider 선이 `scaleUniform = min(scaleX, scaleY)`가 아니라 `scaleX`/`scaleY`로 따로 늘어남. 같은 모델 안에서 계산기 라운드 외곽, LCD, 버튼 테두리 가로/세로 굵기가 다르거나 계산기 외곽/LCD/버튼 radius가 타원형으로 찌그러짐. shadow/radius 시각 굵기나 글자 glyph가 `scaleX` 또는 `scaleY`로 명백히 늘어남 |
| S22 current comparison coverage | S22 현재 코드 캡처가 리포트에 누락됨 | 전체 사이즈 검증에서 S22 current comparison capture를 생략함 |

프로젝트 로컬 스킬 [.codex/skills/android-ui-visual-qa/SKILL.md](../../.codex/skills/android-ui-visual-qa/SKILL.md) / [.claude/skills/android-ui-visual-qa/SKILL.md](../../.claude/skills/android-ui-visual-qa/SKILL.md)는 이 숫자 게이트를 먼저 읽고 설명하도록 강제한다.
- 나머지 Compact: `hw.ramSize=3072M`, `vm.heapSize=512M`, `hw.cpu.ncore=4`.
- 모든 AVD: `hw.gpu.enabled=yes`, `hw.gpu.mode=host`.
- 매니페스트가 단일 진실. 변경은 [Patch-AvdConfigs.ps1](../../scripts/agent-loop/Patch-AvdConfigs.ps1) 통해서만.
- `hw.cpu.ncore=6`은 호스트 CPU 코어 ≥ 8이어야 안전. 호스트가 그보다 적으면 매니페스트의 `ncore` 값을 일괄 4로 낮추고 별도로 SSOT를 갱신한다.

### 10.5 install 재시도

- `adb install` broken-pipe(`cmd: Failure calling service package: Broken pipe (32)`) 또는 `NullPointerException`은 SystemUI ANR로 PackageManager가 일시 죽었을 가능성이 가장 크다.
- 가드: install 3회 재시도. 재시도 전마다 `Handle-SystemUiAnr`(30초 대기) → `pm path android` 재폴링 → install 재시도.

### 10.6 매트릭스 절차를 어긴 임시 패치 금지

- 위 가드를 우회하기 위해 스크립트 안에 별도 매트릭스 흐름(예: dump 빈도 캡 무시, ANR 즉시 탭)을 추가하지 않는다.
- 필요하다고 판단되면 본 SSOT를 갱신한 다음 스크립트를 같이 갱신한다. 두 곳이 항상 같은 의미를 유지하도록 한다.
