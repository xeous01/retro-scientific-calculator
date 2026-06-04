# 2026-06-04 전체 매트릭스 실행 및 정체 참원인 리포트

## 결론

- 현재 코드 기준 전체 매트릭스는 1차 `59.3분`에 완료됐다. 1차 결과는 `OK 13 / failed 1 / unsupported 1`이었다.
- 실패한 모델은 `pixel_8_standard` 1개이며, 참원인은 boot/connect가 아니라 `INSTALL_FAILED_INSUFFICIENT_STORAGE`였다.
- `pixel_8_standard`의 `userdata-qemu.img.qcow2`가 `8.9GB`까지 커져 install이 3회 실패했다. 해당 AVD의 userdata overlay만 삭제한 뒤 subset 재시도했고, `6분`에 `OK`, 4컷 모두 `PASS`로 회복했다.
- 장시간 AVD 전환 정체의 참원인은 `DeviceMatrix_*` raw `qemu-system-x86_64-headless.exe` 잔류와 stale/offline ADB transport다. 이번 보강 run에서 각 row 시작 전 이전 row의 raw qemu 프로세스가 2개씩 반복 발견되어 정리됐다.

## 실행 산출물

| 항목 | 경로 |
|---|---|
| 최종 runlog | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-runlog.json` |
| 1차 full runlog 백업 | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-runlog-full-0732.json` |
| 최종 숫자 분석 | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-analysis.md` |
| 최종 자동 리포트 | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-report.md` |
| upscale pairs | `docs/quality/ui-evidence/2026-06-04/upscale-pairs/` |

## 시간 결과

| 실행 | 결과 |
|---|---|
| 전체 매트릭스 1차 | `59.3분`, `OK 13 / failed 1 / unsupported 1` |
| `pixel_8_standard` storage 정리 후 subset | `6분`, `OK 1 / failed 0` |
| 최종 분석 집계 | `PASS 25 / WARN 17 / FAIL 10 / UNSUPPORTED 8`, `Overall FAIL` |

## 참원인 1: AVD 전환 정체

이번 실행에서 장시간 정체는 재현되지 않았다. 이유는 매 row 시작 전 raw `DeviceMatrix_*` process cleanup을 추가했기 때문이다.

1차 full runlog 기준, `lowend_compact` 이후 거의 모든 row 시작 전에 이전 row의 `qemu-system-x86_64-headless.exe` 2개가 남아 있었다. 스크립트는 이들을 `raw_process_cleanup_before_boot`로 종료한 뒤 다음 AVD를 부팅했다.

이 증거로 볼 때 이전 30분 이상 정체의 참원인은 앱 UI나 특정 PNG 캡처가 아니라, 매트릭스 timeout/row 전환 뒤 남은 matrix-owned qemu 프로세스와 stale ADB transport가 다음 AVD boot/connect 감지를 방해한 것이다.

## 참원인 2: `pixel_8_standard` 실패

1차 full matrix의 `pixel_8_standard`는 `adbOnline`과 `sysBootCompleted`까지 정상 도달했다.

실패 지점은 install 단계다.

- 오류: `INSTALL_FAILED_INSUFFICIENT_STORAGE: Failed to override installation location`
- AVD 상태: `.android-device-matrix/DeviceMatrix_pixel_8_standard.avd/userdata-qemu.img.qcow2`가 `8.9GB`
- 조치: 해당 AVD의 `userdata-qemu.img.qcow2`만 삭제
- 재시도 결과: `pixel_8_standard` subset `OK`, 4컷 `PASS`

따라서 `pixel_8_standard`의 1차 실패는 UI 회귀도 boot stall도 아니고, AVD userdata overlay 누적에 따른 저장공간 고갈이다.

## offline transport 확인

`pixel_8_standard` subset 재시도에서는 boot heartbeat가 다음 순서로 기록됐다.

| elapsed | 상태 |
|---:|---|
| 4.3s ~ 34.2s | `emulator-5554: offline` 반복 |
| recovery | `adb_reconnect_offline_after_repeated_offline` |
| 38.5s | `emulator-5554: device: DeviceMatrix_pixel_8_standard` |

즉 offline transport는 실제로 존재했고, `adb reconnect offline` 후 40초 안에 회복됐다. 이번에는 이 증거가 runlog에 남았기 때문에 장시간 정체로 묻히지 않았다.

## 남은 시간 병목

이번 1차 전체 매트릭스는 59.3분으로, 목표 30~50분보다 길다. 다만 단일 row가 30분 이상 정체되지는 않았다.

남은 시간의 주된 원인은 다음이다.

- 모든 row를 `-no-snapshot-load` cold boot로 시작한다.
- 대부분 row에서 SystemUI ANR wait가 1회 이상 발생해 30초 대기가 누적된다.
- 정상 row도 boot 약 45~73초, launch 약 49~63초, capture 약 114~182초가 든다.

30~50분대로 줄이려면 이번 cleanup/heartbeat 보강 다음 단계로 `clean quickboot snapshot`과 한 AVD 내 4컷 연속 캡처 중복 제거가 필요하다.

## 적용한 재발 방지

- `Capture-AndroidDeviceMatrix.ps1`
  - `adb devices` timeout wrapper 추가
  - `bootHeartbeats[]` 추가
  - `bootRecoveryActions[]` 추가
  - 각 row 시작 전 `DeviceMatrix_*` raw emulator/qemu process cleanup 추가
  - 반복 offline transport에서 `adb reconnect offline` 1회 수행
- `docs/agents/emulator-loop.md`
  - row 시작 전 raw process cleanup 룰 추가
  - boot heartbeat 기반 원인 판정 룰 추가
  - `INSTALL_FAILED_INSUFFICIENT_STORAGE`는 해당 slug userdata overlay만 정리 후 재시도하도록 명시
- `.codex/skills/android-emulator-fast-loop/SKILL.md`, `.claude/skills/android-emulator-fast-loop/SKILL.md`
  - Codex/Claude 공통 matrix timing/root-cause 룰 동기화

## 검증

- `Capture-AndroidDeviceMatrix.ps1` parser: PASS
- `dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --filter "AgentLoopScriptTests|MainPageXamlTests"`: `34/34 PASS`
- 전체 매트릭스 1차: 완료, `59.3분`
- `pixel_8_standard` storage 정리 후 subset: 완료, `6분`, 4컷 `PASS`
