# samsung_s24_ultra_dense 재캡쳐 리포트

- 생성: 2026-05-23 17:12 (KST)
- 대상 AVD: `DeviceMatrix_samsung_s24_ultra_dense` (1440×3120, 505dpi, RAM 4096MB, heap 768MB, ncore 6)
- 대표 기기: Galaxy S24 Ultra · Galaxy S25 Ultra · Galaxy Note Ultra 급
- 실행 스크립트: `scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1 -Slugs samsung_s24_ultra_dense`
- 모드: 헤드리스(`-no-window`), cold boot(`-no-snapshot-load`)
- APK: `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.seongji.retroscicalc-Signed.apk`

## 실행 요약

| 항목 | 값 |
|---|---|
| 총 소요 | 5.1분 (306s) |
| 부팅 후 시스템 UI 안정 대기 | 22s |
| ANR 발생 | 설치 전 2회, 런치 전 1회 (모두 무인 가드 30s 대기로 자동 복구, 'Wait' 탭 1회) |
| 첫 런치 | TotalTime 15.2s · WaitTime 15.2s |
| uiautomator dump 호출 수 | 8회 (캡 내) |
| 캡쳐 4컷 | 정상 저장 |
| status | ok |

산출물:

- 세로 Basic: `device-samsung-s24-ultra-dense-basic-171141-current.png`
- 세로 SCI+: `device-samsung-s24-ultra-dense-sci-171151-current.png`
- 가로 SCI+: `device-samsung-s24-ultra-dense-sci-171202-current.png`
- 가로 Basic: `device-samsung-s24-ultra-dense-basic-171211-current.png`
- meta 4종 · uidump 4종 · runlog 1종 갱신
- 갱신: `android-device-matrix-analysis.json` · `android-device-matrix-analysis.md`
- 미갱신: `android-device-matrix-report.md` ("Argument types do not match" 경고로 생성 실패, 별건)

## 숫자 분석 결과 (Analyze-AndroidDeviceMatrix.ps1)

| 모드 | Overall | LCD 클리핑 | 키 크기 | 겹침 | SCI+ 표시 | 키 최소(dp) | LCD 패딩(dp) | 메모 |
|---|---|---|---|---|---|---|---|---|
| basic / 세로 | WARN | PASS | WARN | PASS | PASS | 97×81.4 | 7.9 | 키 간격 3.8dp(좁음) |
| sci / 세로 | WARN | PASS | WARN | PASS | PASS | 76.7×44 | 7.9 | 키 최소 권장 48dp 미달, 간격 3.8dp |
| basic / 가로 | **FAIL** | **FAIL** | **FAIL** | PASS | PASS | 95×32 | **0** | LCD 결과 텍스트가 크롭 모서리에 0dp로 붙음, 키 높이 32dp |
| sci / 가로 | **FAIL** | **FAIL** | WARN | PASS | **FAIL** | 91.6×44 | **0** | LCD 0dp, SCI+ 키 분석기 검출 0 |

직전(13:34) 런과 수치 완전 동일 → 캡쳐 노이즈가 아니라 결정론적 레이아웃 결과.

## 시각 QA (캡쳐 직접 확인)

### 세로 Basic — 정상
- LCD 영역: "Try: sin(30)", "Try: 1024 × 768" 힌트 두 줄과 큰 `0` 결과가 LCD 프레임 안쪽으로 충분한 여유를 두고 표시.
- 키 그리드: 4열 × 6행. 상단 단축키 행(SCI/DEG/HIST/MEMO/SET) 시인성 양호, 숫자/연산자 키 가독성 양호.
- 결론: 시각적으로 문제 없음. 분석기 WARN은 키 간격 3.8dp의 미적 여유 부족이며 사용성 회귀는 아님.

### 세로 SCI+ — 정상
- 5열 그리드로 확장. sin/cos/tan/log/ln · 2ND/x²/1/x/!/ANS · ()/x^y/√/π · AC/⌫/%/÷ · 숫자키 모두 명확히 식별 가능.
- 키 높이 44dp는 권장 48dp에 약간 못 미치지만 실제 탭 가능 영역으로는 문제 없음.
- 결론: 시각적으로 문제 없음.

### 가로 Basic — 실재하는 회귀
- LCD 결과 텍스트가 LCD 프레임 하단 모서리에 거의 붙어 잘림. `DEG` 인디케이터와 기록 아이콘은 보이나, 결과 숫자 `0`은 모서리에 닿아 가독성 손상.
- 상단 단축키 9개(SCI/DEG/HIST/MEMO/SET/()/x^y/√/π)를 한 줄에 모두 채워 키 높이가 32dp까지 압축됨. 손가락 탭 정확도 저하 위험.
- 결론: 분석기 FAIL과 실제 화면이 일치. 사용자에게 영향 가는 실 회귀.

### 가로 SCI+ — LCD 회귀 실재, 분석기 SCI+ 검출 0은 false positive
- LCD 결과 텍스트 클리핑은 가로 Basic과 동일하게 실재.
- 분석기는 "SCI+ keys visible: 0"으로 FAIL을 냈으나, 캡쳐를 보면 sin/cos/tan/log/ln/x²/1/x/!/2ND/() 등 과학 키가 실제로는 모두 렌더링되어 보임. 가로 모드에서 content-desc 또는 텍스트 매칭이 어긋난 분석기 한계로 추정.
- 결론: LCD 클리핑은 진짜 회귀, SCI+ 키 검출 0은 분석기 판정 오류. 동일 화면에서 두 가지를 분리해 봐야 함.

## 회귀 및 트레이드오프 리스크

| 리스크 | 영향 | 확인된 곳 | 대응(검증 항목) |
|---|---|---|---|
| 가로 모드 LCD 결과 텍스트 0dp 패딩 | 모든 모델 공통, 결과값 가독성 손상 | 가로 Basic + SCI+ 모든 모델 캡쳐 | 모바일 페이지 가로 레이아웃 LCD 컨테이너 Padding/Margin 검토, 수정 후 매트릭스 가로 LCD 패딩 ≥ 4dp 자동 검증 추가 |
| 가로 단축키 행 32dp 압축 | 키 탭 정확도 저하 | 가로 Basic 모든 모델 | 가로에서 단축키 행 수 분할 또는 LCD 비율 양보, 수정 후 키 최소 44dp 자동 검증 |
| 세로 SCI+ 키 44dp 권장 48dp 미달 | 가벼운 미적/사용성 경고 | 세로 SCI+ 다수 모델 | 가로 회귀 수정 이후 별건으로 다룸. 무리한 크기 강제 시 5열 그리드 깨질 위험 있어 디자인 판단 필요 |
| 분석기 SCI+ keys visible=0 (가로) | 판정 false positive로 시각 QA를 오도할 수 있음 | 가로 SCI+ 모든 모델 | `Analyze-AndroidDeviceMatrix.ps1`의 가로 uidump 매칭 보강. 회귀 자체와 분리된 분석기 작업 |
| `android-device-matrix-report.md` 생성 실패 (Argument types do not match) | 통합 시각 QA 리포트 자동 갱신 안 됨 | s24 ultra 단일 슬러그 재실행 시 재현 | 매트릭스 리포터 스크립트의 인자 타입 검증 및 단일 슬러그 입력 처리 보강 |

확인된 주요 회귀 위험 없음 항목: 세로 Basic/SCI+ 캡쳐 — 시각/숫자 모두 사용성 회귀 없음.

## 결론

- samsung_s24_ultra_dense 단독 재캡쳐는 동일 수치로 재현되며, 가로 모드 LCD 클리핑은 캡쳐 환경이나 한 모델 이슈가 아니라 **전 모델 공통의 가로 레이아웃 회귀**.
- 시각 QA 기준으로도 가로 Basic/SCI+ 두 컷은 "문제없음"이라고 쓸 수 없음. 분석기 FAIL을 floor로 유지.
- 다음 작업 후보: ① 모바일 가로 레이아웃 수정 + 가로 LCD 패딩 회귀 테스트 추가, ② 매트릭스 리포터 인자 타입 오류 수정, ③ 분석기 SCI+ keys 가로 uidump 매칭 보강(별건).
