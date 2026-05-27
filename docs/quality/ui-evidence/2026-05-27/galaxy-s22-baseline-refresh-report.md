# Galaxy S22 Ultra 실기기 baseline 갱신 리포트

## 결과

| 항목 | 값 |
|---|---|
| 판정 | `PASS` |
| 대상 기기 | SM-S908N / `R5CT21P7QQA` |
| APK | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk` |
| APK SHA-256 | `88840C576909AAB62A581C9B6B26427CE4892ED42E31958495C59E2ABDD6A92D` |
| 설치 방식 | Debug ARM64, `EmbedAssembliesIntoApk=true` |
| 설치 결과 | `Success` |
| 실행 결과 | `TotalTime=3766ms`, `WaitTime=3768ms`, `launchSeconds=4.6` |
| baseline 위치 | `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/` |
| 직전 baseline 백업 | `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-191829/` |
| 17:00 원본 백업 | `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-170006/` |

## 교체 범위

| 파일 종류 | 현재 baseline 수 | 직전 baseline 대비 변경 |
|---|---:|---:|
| PNG | 18 | 18 |
| XML | 7 | 0 |

## 확인 내용

- `main-basic-portrait.png`, `main-sci-portrait.png`, `main-basic-landscape.png`, `main-sci-landscape.png`를 직접 열어 캡처 화면을 확인했다.
- 전화/알림 팝업 오염은 보이지 않았다.
- 가로→세로 복귀 찌그러짐 수정 APK 기준으로 다시 캡처했다.
- 최종 `main-basic-portrait.png`/`main-sci-portrait.png`는 세로 버튼 row가 얇게 눌리는 회전 회귀 화면이 아니다.

## 테스트

- `dotnet test tests\ScientificCalculator.Mobile.Tests\ScientificCalculator.Mobile.Tests.csproj --filter "MainPageXamlTests|MainViewModelTests|XamlBaselineSnapshotTests"`: 57/57 `PASS`.
