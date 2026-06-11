# 현재 Android UI 증거 인덱스

**갱신일:** 2026-06-11 (MAX 스트레스 전체 매트릭스 완료 후)
**목적:** 날짜별 `docs/quality/ui-evidence/` 산출물 중 현재 코드 기준으로 어떤 캡처를 최종 판단에 써야 하는지 고정한다.

## 결론

현재 코드의 전체 기종 매트릭스 기준 증거는 **[2026-06-11](2026-06-11/) 폴더의 MAX 스트레스 매트릭스**다.

- 14개 지원 기종 전부 `ok` (midrange_18x9 포함), `zflip6_cover_square`만 정책상 미지원.
- 모든 캡처에 **MAX 길이 스트레스 시드** 포함: `M=-999,999,999`(표시 가능 최장 14자) + 미니 히스토리 35자×3행.
- 스트레스 증거 게이트(stressEvidence)·M=↔미니 히스토리 충돌 게이트(memHist overlap) 전 캡처 통과 — **텍스트 충돌 0건**(최소 가로 간격 `classic_16x9` 21.7dp).
- 직전(2026-06-10) 매트릭스는 스트레스 OFF 증거로, M= 표시가 없는 것이 정상이다.

## 현재 APK 기준

| 항목 | 값 |
|---|---|
| APK | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.seongji.retroscicalc-Signed.apk` |
| SHA-256 | `02D8BA5D0A55CDAA08418FEDDA91FAA3B117AD5F95AD0DEC804145F8848AE0D6` |
| APK timestamp | 2026-06-10 17:57:32 |
| 2026-06-11 매트릭스 mode | `ColdMatrix` + `-StressMemoryHistory` (3배치 분할, runlog 병합) |

## 2026-06-11 Matrix 상태 (현재 최종)

주요 파일:

- [android-device-matrix-runlog.json](2026-06-11/android-device-matrix-runlog.json) — 15 entries, `stressMemoryHistory=true`
- [android-device-matrix-report.md](2026-06-11/android-device-matrix-report.md)
- [android-device-matrix-analysis.md](2026-06-11/android-device-matrix-analysis.md)
- [android-device-matrix-analysis.json](2026-06-11/android-device-matrix-analysis.json)
- [baseline-scale-manifest.json](2026-06-11/baseline-scale-manifest.json)

요약:

| 항목 | 값 |
|---|---:|
| runlog 모델 상태 | `ok` 14, `unsupported_by_policy` 1 |
| 지원 캡처 | 52 (원본 + scale 각 52장) |
| 자동 분석 집계 | PASS 0 / WARN 40 / FAIL 12 / UNSUPPORTED 8 |
| 자동 분석 verdict | `FAIL` (아래 기하 클러스터 때문, 캡처/시드 문제 아님) |
| 스트레스 증거·충돌 게이트 | 전 캡처 PASS |

잔여 FAIL 12건 — 전부 **기하(geometry) 클러스터**로 다음 수정 대상이다:

| 클러스터 | 캡처 | 증상 |
|---|---|---|
| 가로 결과 수직 치우침 | `pixel_7a`·`pixel_8`·`xperia`·`classic`·`legacy` landscape ×2 | 결과 ink가 위로 ~5dp 치우침(폰트 상부가 가로바에 근접), 일부 하단 경계 접촉/잘림 |
| tab_s9 portrait | `tab_s9_tablet` portrait ×2 | vcenter -5.84dp 위 치우침 (기지 백로그) |

## 이전 증거 폴더

- [2026-06-10](2026-06-10/): 스트레스 OFF cold matrix (구 APK 12기종 + 신 APK S22/tab_s9/budget 혼합 merge). M= 표시가 없는 것이 정상.
- 2026-06-11 폴더 루트의 `from-2026-06-10__*` PNG 104장과 `current-final-pngs/` 하위 폴더는 06-10 증거를 복사해 모은 **과거 컬렉션**이며, 이번 MAX 스트레스 매트릭스로 대체되었다. 원본은 `2026-06-10/`에 그대로 있으므로 사용자 승인 시 삭제 가능하다.
- 2026-06-11 오전의 S22 부분 캡처(0737xx 8장)는 배치 1의 S22 4슬롯(1315xx~1316xx)으로 대체되어 삭제됨.

## Evidence 정리 규칙

앞으로 Android evidence를 정리할 때는 바로 삭제하지 않는다.

1. 최신 `android-device-matrix-runlog.json`이 참조하는 PNG 목록을 먼저 뽑는다.
2. runlog/report/meta/uidump/analysis/manifest는 기본 보존한다.
3. 지울 후보는 먼저 같은 날짜 폴더 아래 `_archive-before-cleanup/<HHmmss>/`로 이동한다.
4. 이동 후 runlog 참조 PNG, 주요 report/json/md, 현재 인덱스 파일이 모두 non-empty인지 확인한다.
5. 사용자가 명시적으로 "보관본도 삭제"라고 말하기 전에는 archive를 삭제하지 않는다.
