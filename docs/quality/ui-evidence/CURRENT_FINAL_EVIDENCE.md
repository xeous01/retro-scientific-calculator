# 현재 Android UI 증거 인덱스

**갱신일:** 2026-06-12 (DSEG 폰트 디센더 패치 + 전체 14기종 회귀 완료)

## 결론 (최신)

현재 코드의 최종 증거는 **[2026-06-12](2026-06-12/) 전체 매트릭스**(폰트 패치 `e988fe5` 반영, 스트레스 ON, 15 entries 전부 ok)다.

- 집계 **WARN 50 / FAIL 2 / UNSUPPORTED 8** — 잔존 FAIL은 `tab_s9_tablet` portrait vcenter ×2뿐(기존 백로그, 폰트 무관).
- 사용자 보고 3건(xperia/flagship 가로 하단 잘림, legacy 가로 우측 잘림) 전부 해소 — 원인은 DSEG 폰트의 descent=0 선언이었고 폰트 패치로 전 기종에서 소멸.
- 최종 PNG 104장(runlog 참조 52 + scale 52). 아래 2026-06-11 항목들은 "폰트 패치 전" 기준의 과거 증거다.
**목적:** 날짜별 `docs/quality/ui-evidence/` 산출물 중 현재 코드 기준으로 어떤 캡처를 최종 판단에 써야 하는지 고정한다.

## 결론

현재 코드의 전체 기종 매트릭스 기준 증거는 **[2026-06-11](2026-06-11/) 폴더의 18:35~19:28 전체 cold 매트릭스**(스트레스 ON, 가로 비대칭 패딩 코드, 커밋 `a5f2c3e`)다.

- 13개 기종 `ok` + `zflip6_cover_square` 정책 미지원 + `flagship_xxxhdpi` 부분(slug `install failed`→userdata wipe 후 portrait 2장+sci landscape 확보, basic landscape 누락).
- 모든 캡처에 **MAX 길이 스트레스 시드**: `M=-999,999,999`(최장 14자) + 미니 히스토리 35자×3행. 충돌 게이트 전 캡처 통과(텍스트 충돌 0건).
- **가로 콤마 꼬리 클립 수정 반영**: TranslationY→비대칭 패딩으로 pixel_7a/pixel_8/classic/legacy/lowend/s24/midrange/budget/tab_s9 가로 꼬리 복원·vcenter PASS/WARN.
- **잔존 FAIL 6**: xperia 가로 ×2(commaTail 0px — AVD 렌더 특이 클립 백로그), tab_s9 portrait ×2(vcenter 기존 백로그), flagship ×2(미캡처 1 + 가로 클립 1).
- 게이트: vcenter / bottomClip / memHist overlap / stressEvidence / **commaTail(콤마 꼬리 존재 — 꼬리 4px@420dpi 미만이면 위치 무관 FAIL)**.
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
| runlog 모델 상태 | `ok` 13, `unsupported_by_policy` 1, `failed` 1(flagship 부분) |
| 최종 PNG | 99장 (runlog 참조 원본 51 + scale 48) |
| 자동 분석 집계 | PASS 0 / WARN 46 / FAIL 6 / UNSUPPORTED 8 |
| 자동 분석 verdict | `FAIL` (아래 잔존 클러스터 때문, 캡처/시드 문제 아님) |
| 스트레스 증거·충돌 게이트 | 전 캡처 PASS |

잔존 FAIL 6건:

| 클러스터 | 캡처 | 증상 |
|---|---|---|
| AVD 렌더 특이 클립 | `xperia_1v_long_21x9` landscape ×2, `flagship_xxxhdpi` sci landscape | commaTail 0px — 콤마가 점으로 보임(동일 폰트·밀도·코드에서 두 AVD만 발생, 백로그) |
| flagship 캡처 누락 | `flagship_xxxhdpi` basic landscape | slug `install failed`(userdata 8.6GB wipe 후 부분 성공) |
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
