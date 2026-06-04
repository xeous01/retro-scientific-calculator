# 2026-06-04 FastMatrix 시간효과 및 PASS/FAIL 리포트

## 결론

- `-FastMatrix` 옵션을 추가했다.
- `FastMatrix`에서도 모든 지원 기기는 기존과 같이 4상태를 캡처한다.
  - `portraitBasic`
  - `portraitSci`
  - `landscapeBasic`
  - `landscapeSci`
- `FastMatrix`에서도 각 AVD에는 현재 APK를 설치한다. 이번 APK SHA-256은 `6659FE57B3B1087B056AB7BF77BD718E75AFFE95A802659F4EF4B4774F879FE8`이다.
- full multi-slug 실행에서는 여러 AVD를 동시에 keep-alive로 남기지 않았다. 호스트 메모리와 SystemUI ANR 위험 때문에 순차 안전 모드로 실행했다.
- 시간효과는 cold full `59.3분` 대비 FastMatrix full `55.1분`으로 `4.2분` 단축, 약 `7.1%` 개선이다.
- 최종 merged 분석은 `PASS 25 / WARN 17 / FAIL 10 / UNSUPPORTED 8`, `Overall FAIL`이다. 실패 모델 행은 없다.

## 실행 산출물

| 항목 | 경로 |
|---|---|
| FastMatrix full runlog 백업 | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-runlog-fastmatrix-full-0901.json` |
| 최종 merged runlog | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-runlog.json` |
| 최종 숫자 분석 | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-analysis.md` |
| 최종 자동 리포트 | `docs/quality/ui-evidence/2026-06-04/android-device-matrix-report.md` |
| upscale pairs | `docs/quality/ui-evidence/2026-06-04/upscale-pairs/` |

## 시간 비교

| 실행 | 시간 | 결과 |
|---|---:|---|
| Cold full matrix 기준 | `59.3분` | `OK 13 / failed 1 / unsupported 1`, 이후 Pixel 8 storage 정리 후 최종 OK |
| FastMatrix full 1차 | `55.1분` | `OK 13 / failed 1 / unsupported 1` |
| FastMatrix S22 subset 재시도 | `5.0분` | `OK 1` |

FastMatrix full 1차 기준으로 cold full 대비 `4.2분` 단축됐다. 개선 폭이 크지 않은 이유는 이번 full multi-slug 실행에서 여러 AVD 동시 keep-alive를 의도적으로 사용하지 않았고, 현재 APK 설치와 4상태 캡처/안정화 게이트를 모두 유지했기 때문이다.

## 실패 및 복구

FastMatrix full 1차에서 `galaxy_s22_ultra_user`가 실패했다.

- 실패 지점: install
- 오류: `INSTALL_FAILED_INSUFFICIENT_STORAGE`
- 확인: `.android-device-matrix/DeviceMatrix_galaxy_s22_ultra_user.avd/userdata-qemu.img.qcow2`가 `9.2GB`
- 조치: 해당 AVD의 `userdata-qemu.img.qcow2`만 삭제
- 재시도: `-FastMatrix -IncludeBaseline -Slugs galaxy_s22_ultra_user`
- 결과: `302.8초`, 4컷 `PASS`

이 실패는 `FastMatrix` 자체 문제가 아니라 AVD userdata overlay 누적 문제다.

## 최종 PASS/WARN/FAIL

최종 merged 분석 기준:

| Verdict | Count |
|---|---:|
| PASS | 25 |
| WARN | 17 |
| FAIL | 10 |
| UNSUPPORTED | 8 |

모델 행 기준:

| 상태 | Count |
|---|---:|
| ok | 14 |
| failed | 0 |
| unsupported_by_policy | 1 |

잔여 `FAIL 10`은 실행 인프라 실패가 아니라 기존 UI 비율/패딩 클러스터다.

- `zfold7_outer_narrow` portrait: miniHistory/resultTop 비율
- `zfold7_inner_split` portrait: columnGap 비율
- `tab_s9_tablet` portrait/landscape: columnGap/rowGap 및 landscape LCD pad0
- `legacy_mdpi` SCI portrait/landscape: columnGap 비율

## 구현 내용

- `Capture-AndroidDeviceMatrix.ps1`
  - `-FastMatrix` 옵션 추가
  - runlog 최상위 `matrixMode`, `apkHash` 기록
  - row별 `matrixMode`, `apkHash`, `installSkipped=false`, `reusedAvd`, `keptAlive` 기록
  - 같은 AVD가 이미 실행 중이면 serial 재사용 가능
  - 단일 slug FastMatrix 성공 시 emulator keep-alive 가능
  - multi-slug FastMatrix에서는 `fast_matrix_multi_slug_keepalive_disabled` note를 남기고 순차 안전 모드로 실행
- `AgentLoopScriptTests`
  - `FastMatrix`, `apkHash`, `installSkipped=false`, AVD reuse/keep-alive 문자열 가드 추가

## 판단

이번 `FastMatrix`는 “전체 캡처 수를 줄이지 않고 현재 APK 설치도 유지한다”는 조건을 만족했다. 다만 full matrix에서 여러 AVD를 동시에 keep-alive하지 않았기 때문에 시간 개선은 7.1%로 제한적이다.

개발 중 반복 루프에서는 `-FastMatrix -Slugs pixel_7a_compact`처럼 단일/소수 slug에 사용할 때 효과가 크다. 최종 릴리즈 증거는 기존 cold full matrix를 유지하는 것이 안전하다.

