# 인수인계 노트 (Codex ↔ Claude 공통)

이 파일은 한 세션의 마지막 상태와 "다음에 뭐 할 수 있는지"를 다음 세션(Codex이든 Claude이든)이 그대로 이어받을 수 있게 적어 두는 한 곳이다. **사용자가 "다음에 뭐 해?", "계획 중 남은 게 뭐야?", "이어서 작업해", "인수인계", "직전 세션 요약" 같은 말을 하면 가장 먼저 이 파일을 읽는다.**

라우팅 등록은 [CLAUDE.md](../../CLAUDE.md) / [AGENTS.md](../../AGENTS.md) 라우팅 인덱스에 있다.

## 갱신 규칙

- **세션을 마치기 전에 이 파일을 갱신한다.** 사용자에게 "끝났다 / 다음 뭐 할까?" 식으로 보고하기 직전이 갱신 시점이다. 갱신하지 않은 채로 세션을 종료하면 다음 세션이 사용자에게 다시 물어야 한다.
- **다음 4개 섹션을 항상 함께 갱신한다**: ① 직전 세션 요약(1~3줄), ② 현재 상태(브랜치/최근 커밋/디바이스), ③ 백로그(다음에 할 수 있는 일), ④ 컨텍스트/유의 사항.
- **백로그 항목 형식**: 한 줄 제목 + 트리거(어떤 사용자 발화나 상황에서 이걸 꺼낼지) + 스코프(얼마나 큰 작업인지) + 폰/AVD 필요 여부.
- **완료한 항목은 즉시 백로그에서 제거**한다. 백로그는 "현재 시점의 살아있는 다음 옵션"만 담는다 — git log를 다시 만드는 게 아니다.
- **갱신 출처 표기**: 각 갱신 끝에 `(updated: YYYY-MM-DD, by Claude|Codex, commit <short-sha>)` 한 줄. 이 줄이 stale인지 판단하는 신호.
- Codex/Claude 양쪽이 같은 규칙을 따른다. 한쪽이 갱신을 빼먹으면 다른 쪽이 사용자에게 다시 물어야 하므로 비용이 양쪽에 똑같이 떨어진다.
- 백로그가 비면 "현재 백로그 없음"이라고 명시한다. 빈 섹션을 두지 않는다.

## 직전 세션 요약

2026-06-01 Claude S22 baseline 재설계 검증·커밋 세션("남은거 모두 진행"): 직전 세션이 working tree에 절반 남겨둔 **S22 baseline 재설계**(2026-05-31 Codex 상담분)를 검증·완결. 미커밋 17파일 정체 규명: ceb014c가 이미 `S22UltraSizing` 새 상수(`PortraitLayoutAGapDp=9`, `LandscapeLayoutAGapDp=6`, `InnerShellPaddingDp=6`, `PortraitDisplayHeightDp=212`, `LandscapeDisplayHeightDp=108`, `LandscapeGapDp=0`)+`MainViewModel` 속성을 커밋했고, working tree는 그걸 소비하는 `MainPage.xaml`/`.xaml.cs`(외곽 root padding 6,6,6,8→0·내곽 10→6·세로 LCD→첫행=A gap 9dp·행 사이=C gap 3.8dp 분리·가로 LCD 120→108·gap 0·A gap 6dp·가로 A gap을 `ApplyLandscapeKeypadStart` 단독 소유로 SCI/큰화면 트리거 A gap 0 덮어쓰기 회귀 차단·`LargeLandscapeGap` VSM 제거)+테스트/스냅샷+에뮬레이터 자동 정리 스크립트+문서. 컴파일+타깃 70/70 PASS 확인 후 사용자 결정(범위=재설계 검증·커밋만, 검증=subset→전체). 재설계 Debug x64 APK 새 빌드 → subset 4종(S22 PASS) → **전체 15종 매트릭스(56.2분, 14 OK/0 fail)**. 결과: 지원 52건 **PASS 17/WARN 14/FAIL 21 = 2026-06-01 재분석과 동일(게이트 회귀 중립)**, **galaxy_s22_ultra_user 4캡처 전부 PASS**(A gap 8.8/8.4 일관성·물리 baseline-ratios 정합), 잔여 FAIL 21건 전부 기존 백로그(★0 zfold_inner/가로·16:9 LCD pad/tab_s9 columnGap·rowGap/legacy_mdpi topA·bottomA)로 **재설계 신규 회귀 0**. 시각 확인(S22·classic·lowend·pixel_8 세로/가로): 압축 A gap·화면 채움·엣지 클리핑/왜곡 없음. 전체 테스트 223 PASS/3 FAIL(기존 ThemeServiceStartupTests, 무관). 커밋 `2c63585`(소스+테스트+스냅샷+스크립트+문서 17파일, evidence·.claude 로컬 제외). **Part B 백로그(★0/★1/★2)는 다음 세션으로 이월.** 주의: 재설계는 S22 **기준 디자인 자체**를 바꿨고 게이트가 통과하므로 물리 baseline-ratios와 정합하나, 물리 S22 baseline PNG 재캡처는 폰 미연결로 미수행(필요 시 다음 세션).

2026-06-01 Claude 전기종 비례 스트레치 — 게이트 절대허용오차 + 1.14 제거 세션: 사용자 통찰(비율 게이트는 **스트레치 불변**이라 S22를 충실히 늘이면 PASS여야 함; FAIL은 코드가 스트레치를 깨는 신호)에 따라 전기종 정렬 착수. ① `S22UltraSizing.LargeScreenColumnGapMultiplier(1.14)` **제거** — 큰 화면 column gap을 순수 `×scaleX`로(충실 스트레치). tab columnGap 25.7%→11.1%. ② 실측 분석으로 columnGap FAIL이 둘로 갈림 확인: (a) **큰/넓은 화면 키 divergence**(star-채움 키가 거대해져 gap/key 무너짐 — 진짜 버그), (b) 일반 기종 8~18%는 **3.4dp 작은 간격에 대한 실기기↔에뮬 서브픽셀 측정차**(코드로 못 없앰). ③ 사용자 결정으로 `Analyze-AndroidDeviceMatrix.ps1` 게이트에 **절대허용오차** 추가: columnGap/rowGap 절대 간격차(dp)=`|curr−base|×현재키dp` ≤ `GapAbsToleranceDp(0.6)`면 PASS(투명 기록), 진짜 divergence(수 dp)는 FAIL 유지. 기존 캡처 **재분석(매트릭스 불필요): FAIL 34→21, PASS 7→17.** 남은 FAIL이 진짜 문제로 분류됨 → **다음(Part B)**: ⓐ 가로/16:9 **LCD 결과 텍스트 패딩**(lowend·pixel_7a·xperia·flagship 가로 + classic 세로, pad 0~1.5dp, 10캡처), ⓑ **zfold_inner** catastrophic(rowGap 315%/keyH 49% — 큰화면 키 명시 산출 필요), ⓒ **tab_s9** columnGap 11.1%·rowGap 10.7%(큰화면), ⓓ **zfold_outer** miniHistory/resultTop ~9%, ⓔ **legacy_mdpi** topAOverBottomA 10.5~11%(상/하 A 비대칭). SSOT `emulator-loop.md` 9.8.1에 절대허용오차 명문화. 커밋 예정: MainViewModel/S22UltraSizing(1.14)+Analyze(허용오차)+emulator-loop+handoff(코드 evidence 제외).

2026-06-01 Claude S22 baseline 콤마 기준 재설정 완료 세션: 폰 연결 확인 후, 폰엔 **수정 전 ARM64(05-31 12:55)**가 깔려 있어 "baseline만"으론 불가함을 확인(콤마 수정은 어제 x64/에뮬에만 들어감). ① 세션-전 baseline 잔여 25파일(깨진 2MB PNG 2장 포함)을 `git checkout`로 `acca857` 복원 → ② 수정 소스로 ARM64 **새 빌드+폰 설치**(06-01 08:21, `-SkipBuild` 미사용) → ③ `Refresh-GalaxyS22Baseline.ps1`(콤마 999,999,999 자동입력)로 baseline 재캡처(구본은 `docs/quality/ui-evidence/2026-06-01/galaxy-s22-baseline-before-refresh-082241/` 백업). **main-basic/sci 세로·가로 모두 999,999,999가 안 꺼지고 안 잘림 시각 확인.** `Calculate-BaselineRatios.ps1` 재생성 값이 매트릭스 operative 값과 **정확히 일치**(keyHeight 가로 0.12002·lcdResultTop 세로 0.60759 등 — 커밋돼 있던 acca857 ratios가 stale였고 새 값이 실사용 값; 게이트 기준 불변·백로그 미마스킹, 콤마 수정은 구조 ratios 불변). 깨진 캡처 0. 커밋: baseline PNG 18 + XML 7 + `baseline-ratios.json`. **콤마 이슈 완결.**

2026-05-31 Claude 결과 콤마 꺼짐/잘림 근본수정 세션: 사용자가 "결과 숫자에 천 단위 콤마(`999,999,999`)가 들어가면 텍스트 전체가 아래로 꺼지고, 특히 가로에서 하단이 잘린다. LCD엔 여유가 있는데 왜냐" → 원인 규명 + 수정 + S22 기준 재설정을 요청. **근본 원인(fontTools 실측 확정)**: `Resources/Fonts/DSEG7Classic-Bold.ttf`에 콤마 글리프(U+002C) **부재**(period는 존재, `ascent=1000/descent=0`). 콤마가 들어가면 시스템 폰트로 폴백 → Android 기본 `fallbackLineSpacing`이 줄 높이를 폴백 메트릭까지 팽창 → 결과 라벨이 `VerticalTextAlignment=Start`라 baseline이 내려가고(꺼짐) 커진 descent가 가로 짧은 결과 행(`1.15*`)을 넘쳐 잘림. ("문자열 길이→폰트 축소" 가설은 가로 폰트 고정 22라 기각.) **수정(look-preserving, XAML/formatter 무변경)**: `src/ScientificCalculator.Mobile/MauiProgram.cs`에 `LabelHandler.Mapper`(AutomationId=`Lcd_Result` 한정) 추가 — `SetIncludeFontPadding(false)` + `FallbackLineSpacing=false`(`OperatingSystem.IsAndroidVersionAtLeast(28)` 가드). 기존 `EntryHandler.Mapper` 패턴 차용. **검증**: 에뮬 `emulator-5554` A/B 캡처(`comma-before/after-*`, `comma-fix-landscape-compare.png`)로 가로 콤마 꺼짐/잘림 해소 시각 확인. 호스트 테스트 223 PASS / 3 FAIL(전부 기존 `ThemeServiceStartupTests`, 무관). 클립 취약 5기종(classic_16x9·midrange_18x9·flagship_xxxhdpi·samsung_s24_ultra_dense·galaxy_s22) subset 매트릭스(수정 APK, 비콤마 "0") 회귀 검사: **신규 악화 0, 오히려 galaxy_s22 가로 LCD 패딩 WARN(3.8)→PASS(4.2) 개선**. (총평 FAIL은 기존 columnGap/rowGap/pad0 클러스터 잔존 때문, 콤마 수정과 무관.) **baseline은 콤마 숫자(999,999,999) 기준으로 잡기로 결정** → 로컬 `.agent-loop/Refresh-GalaxyS22Baseline.ps1`(git ignore, 로컬 전용)에 main 4종 캡처 전 콤마 입력 로직 추가(`$SampleNineCount=9`; 좌표는 baseline XML의 Key_9/Key_Clear 중심). **실기기(R5CT21P7QQA) baseline 재캡처는 다음 세션으로 이월**(사용자 퇴근·폰 분리). 커밋: `MauiProgram.cs` + `handoff.md`만(baseline PNG/ratios·evidence 제외).

2026-05-31 Claude 백그라운드 점검 → 전체 매트릭스 현 코드 재확인 세션: 사용자가 "백그라운드로 돌고 있는 게 있냐"고 물었고, 이어 "현 코드로 전체 매트릭스 재확인했는데 진행 중이냐"고 확인했다. 점검 결과 오후 13:37 전체 매트릭스 재실행이 9/15까지 찍고 `classic_16x9` 부팅 직후 멈춰(구동 세션이 닫혀 자식 프로세스 사망 추정) 집계 리포트도 없는 상태였고, 멈춘 헤드리스 에뮬레이터(`DeviceMatrix_classic_16x9`)만 유휴로 떠 있었다. 현 코드 APK(13:33 빌드, 미커밋 4파일 수정이 모두 빌드 이전이라 현 코드 반영 확인)로 `Capture-AndroidDeviceMatrix.ps1 -IncludeBaseline` 전체 15종을 백그라운드 재실행 → 58.3분, 캡처 OK 14/0 fail, 에뮬레이터 정상 종료. **숫자 게이트 총평 FAIL: 지원 52건 중 PASS 7 / WARN 11 / FAIL 34 / 미지원 8** (05-30 대비 FAIL 39→34, PASS 2→7로 소폭 개선). 클러스터: ① columnGap/rowGap 비율 드리프트가 여전히 최다(태블릿 portrait 25.7%, lowend 17.85%, zfold-outer 13%, 다수 가로), ② 가로/16:9 LCD 결과 텍스트 패딩 붕괴(classic_16x9 세로 pad0 포함 lowend/pixel_7a/xperia/flagship 가로 0~1dp), ③ legacy_mdpi top/bottom A 비대칭 FAIL(10.5~11.1%), ④ **zfold7_inner_split 펼친 내부화면 레이아웃 붕괴(편차 300%+, lcdHeight 108.9%)가 신규 최악**, ⑤ xperia/midrange 가로 LCD-A↔A gap 2.9~3.2dp 불일치. 무결점은 pixel_8_standard(FAIL 0, 가로만 WARN)뿐. 코드 변경 없음(검증만). evidence: `docs/quality/ui-evidence/2026-05-31/android-device-matrix-{analysis,report,runlog}` (생성 15:31~32).

2026-05-31 Codex baseline 재설계 상담 세션: 사용자가 S22 baseline 자체 변경 방향을 제안했다. 목표는 `A gap`을 `Outer shell stroke`와 `Inner shell stroke` 사이 간격(`OuterShellPaddingDp` 8dp 수준)과 같게 줄여 계산기가 더 커 보이게 하고, 줄어든 상하 여백을 `LCD outer frame`/`Button body` 크기로 돌리는 것이다. 코드 확인 결과 현재 baseline raw `Top A gap`≈13.3dp, `Bottom A gap`≈13.0dp, `OuterShellPaddingDp`=8.0dp라 A를 약 5dp씩 줄이는 변경이 된다. 가로 `Column gap`/`Row C gap`도 현재 S22 baseline에서 portrait(3.8dp/3.8dp)보다 landscape(8.0dp/6.0dp)가 훨씬 넓어, 새 baseline에서는 landscape gap을 portrait와 같은 절대 dp 또는 같은 비율 기준으로 재정의하는 방향이 후보로 올라왔다. LCD 테두리는 코드상 `DisplayFrameStrokeThicknessDp * ScaleUniform`으로 등방 적용 중이나, 사용자가 보는 “검은 베젤 두께”는 stroke+padding+glass 배치가 섞인 시각 두께일 수 있어 계측 게이트를 분리해야 한다.

2026-05-31 Codex multi-emulator 자동 정리 세션: 사용자가 자동 캡처 때 에뮬레이터가 2대 떠 있으면 불필요한 쪽을 자동 종료해 `adb.exe: more than one emulator` 경고를 막는 룰을 요구했다. `docs/agents/emulator-loop.md`, `AGENTS.md`, `CLAUDE.md`, Codex/Claude `android-emulator-fast-loop` 스킬, `docs/agents/project-memory.md`에 자동 정리 룰을 강화했다. 구현도 함께 반영해 `Capture-AndroidDeviceMatrix.ps1`는 매트릭스 preflight/각 AVD boot 전 기존 emulator serial을 자동 종료하고, `Deploy-AndCapture.ps1`는 visible 단일 루프에서 `-DeviceSerial`이 없을 때 stale `DeviceMatrix_*` AVD만 자동 종료한다. 일반 visible emulator가 2대 이상 남으면 임의 종료/선택하지 않고 serial 명시가 필요하다.

2026-05-31 Codex LCD-to-first-row A gap 변경 세션: 사용자가 `LCD 하단과 SCI 버튼 사이`를 기존 `C gap`이 아니라 `A gap`으로 바꾸라고 요청했다. 코드에서 portrait `LCD→첫 행` gap을 `PortraitAGap`으로 분리하고 버튼 행 사이 C는 `PortraitKeypadRowGap`로 유지했다. landscape는 `LandscapeAGap`을 keypad top margin에 적용했다. analyzer도 `LCD-C`가 아니라 `LCD-A`를 `Top/Bottom A`와 비교하도록 바꿨고, 용어집/AGENTS/CLAUDE/스킬/메모리도 새 정책으로 동기화했다. 검증: targeted tests 60/60 PASS, Debug x64 publish PASS, S22 subset 캡처 완료. 최신 S22 세로 Basic은 PASS(`C=3.8, LCD-A=8.8, A=9.1/8.8`), 세로 SCI는 gap PASS이나 기존 ratio WARN(`rowGapOverKeyHeight=6.51%WARN`). 가로 Basic/SCI는 아직 FAIL: `C≈3.8~4.2, LCD-A=14.1, A=22.5/7.6`, top/bottom A 구조 자체가 불균형이고 기존 landscape baseline redesign 문제가 남아 있다.

2026-05-31 Claude classic_16x9 결과 텍스트 클리핑 — 폰트 clamp 시도 실패/되돌림: classic_16x9(16:9) 세로 `lcd=FAIL(pad=0)`를 결과 폰트 높이 clamp(측정한 `LcdResultLabel.Height × 0.62`)로 고치려 했으나 **재캡처에서 inkRatio·pad 변화 없음(0.745/0)**. 원인: ① 측정한 `LcdResultLabel.Height`(MAUI Fill 높이)가 충분히 커서 clamp 미작동, ② 더 근본적으로 결과 라벨이 글자에 딱 맞게 wrap된(content-sized) 상태라 **폰트를 줄이면 박스도 같이 줄어 pad=0이 그대로** — 폰트 clamp로는 이 게이트를 못 고친다. 시각 확인: classic "0"은 *너무 큰 게 아니라* 오히려 작게 우하단 구석에 박혀 자기 글자 박스를 꽉 채움(S22는 "0"이 또렷+여백 pad8). **clamp 코드 전부 되돌림(c726ea7 상태).** 다음 시도 방향: 폰트 크기가 아니라 **결과 라벨에 세로 여백/최소 높이를 줘 글자가 박스를 꽉 안 채우게**(S22처럼 여백 확보) 하거나, 결과 라벨이 더 큰 star 영역을 실제로 Fill하도록 보장. S22/budget/pixel_8 세로는 무변경(무회귀) 확인. 별도 미커밋: Codex의 정책/스킬/용어 PNG 동시 편집 존재.

2026-05-31 Codex UI 용어 PNG 생성 세션: 사용자가 "용어가 들어있는 png 파일"을 요청해 S22 Ultra baseline `main-basic-portrait.png`/`main-basic-landscape.png` 위에 공용 용어 번호를 표시한 참조 PNG 2장을 생성했다. 이후 사용자가 `LCD outer frame` 3번 표시가 잘못된 것 같다고 지적했고, 확인 결과 처음 PNG의 3번은 검은 베젤 포함 전체가 아니라 안쪽 LCD control에 가까워 잘못된 표시였다. 수정 후 산출물은 `docs/agents/ui-layout-terminology-portrait.png`, `docs/agents/ui-layout-terminology-landscape.png`이며, `Calculator shell / outer stroke`, `Frame band / inset guide`, `LCD outer frame / stroke`, `LCD glass`, `Button body / stroke`, `A gap`, `C gap`, `Column gap`, `First button row / SCI toolbar`를 그림과 범례로 표시한다. `docs/agents/ui-layout-terminology.md`에도 두 PNG 링크를 추가했다.

2026-05-31 Codex UI 용어 SSOT 생성 세션: 사용자가 `main-basic-portrait.png`와 `main-basic-landscape.png` 기준으로 테두리/LCD/버튼/간격 용어를 Codex와 Claude가 같이 쓰게 정리하고 싶다고 요청했다. 새 문서 `docs/agents/ui-layout-terminology.md`를 만들고, 기준 이미지를 `main-basic-portrait.png`/`main-basic-landscape.png`로 명시했다. 핵심 용어는 `Calculator shell`, `Outer shell stroke`, `Frame band`, `LCD outer frame`, `LCD stroke`, `LCD glass`, `Button body`, `Button stroke`, `Button shadow`, `Top A gap`, `Bottom A gap`, `LCD-to-first-row C gap`, `Row C gap`, `Column gap`이며, portrait/landscape에서 같은 구조는 같은 용어를 쓰도록 정리했다. `AGENTS.md`, `CLAUDE.md`, `docs/agents/emulator-loop.md`, Codex/Claude `android-ui-visual-qa` 스킬, `docs/agents/project-memory.md`에 용어집 링크를 추가했다.

2026-05-31 Codex ADB multi-emulator 안전룰 고정 세션: 사용자가 에뮬레이터 실행 창의 `adb.exe: more than one emulator` 반복 경고를 보여줘 확인한 결과, `emulator-5554=DeviceMatrix_xperia_1v_long_21x9`, `emulator-5556=DeviceMatrix_pixel_8_standard`가 동시에 떠 있는데 어떤 도구/루프가 `adb -e shell settings put system screen_off_timeout ...`를 반복 호출한 것이 원인이었다. 앱 버그가 아니라 ADB target ambiguity다. 재발 방지를 위해 `docs/agents/emulator-loop.md`, `AGENTS.md`, `CLAUDE.md`, Codex/Claude `android-emulator-fast-loop` 스킬, `docs/agents/project-memory.md`에 `adb -e` 금지, 모든 ADB 호출 `-s <serial>`/`-DeviceSerial` 필수, 단일 visible 작업 전 stale `DeviceMatrix_*` AVD 확인/정리 룰을 추가했다. `scripts/`, `src/`, `tests/`에는 `adb -e` 문자열이 없는 것까지 확인했다.

2026-05-30~31 Claude LCD 내부 스케일·frame band 등방·QA 게이트 세션: ① 코드 4건 — `LcdContentScale` floor 제거(compact LCD 내부 divider/폰트 비례 축소), `MiniHistoryGrid` 행을 `LcdContentScale`로 스케일(큰 화면 미니히스토리 클리핑 해소), 외곽 셸·내곽·LCD 베젤 `Padding`을 `ApplyShellPaddings()`에서 `scaleUniform` 등방 적용(frame 띠 가로=세로·기기 비례 — 사용자가 classic_16x9에서 "띠가 두껍다" 지적), welcome 코치마크 닫기 ko-KR/resource-id 회귀 수정. ② 검증 게이트 3 — `lcdResultTopOverLcdHeight`/`miniHistoryHeightOverLcdHeight`/`lcdInsetLeftOverTopInset`(≈1.0) + `Format-CompactSummary`(`-FailuresOnly`, 캡처별 전체 게이트 한 줄, 보고 무결성). ③ 매트릭스 15종 확장(비율 16:9·18:9 + 밀도 mdpi/hdpi/xxxhdpi AVD 5종). ④ 전체 15종 매트릭스 재검증: 72분, 14 OK/0 failed, **2 PASS/11 WARN/39 FAIL/8 미지원**. inset 등방 **전 기기 1.0**·A/C gap 전 기기 PASS(무회귀), classic_16x9 frame 띠 비례 일치(시각 확인). 단위 66/66 PASS, APK `2A2FFCFF`. **교훈**: classic_16x9 보고 시 `lcd` 클리핑 FAIL을 빠뜨리고 "양호"라 한 실수 → 보고 무결성 룰(부분추출 금지·금지어 확장)을 스킬+학습문서에 박음. 잔존 1순위 **columnGapOverKeyWidth**(가로 전 기기 8~13%, S22 가로도 FAIL → 공식 문제), classic_16x9 짧은 LCD 결과 텍스트 클리핑(pad0), rowGap(SCI/가로). 커밋: `c726ea7` fix(mobile), `acca857` feat(qa), + docs.

2026-05-30 Codex evidence PNG 정리 세션: 사용자 요청으로 `docs/quality/ui-evidence/2026-05-29/`의 중간 `*-current.png` 96장을 삭제하고, 최신 `android-device-matrix-runlog.json`이 참조하는 마지막 전체 매트릭스 PNG 32장만 남겼다. runlog 참조 PNG 누락 0개 확인. 리포트/메타/XML/upscale-pairs는 삭제하지 않았다.

2026-05-29 Claude 메트릭 일괄 수정 + 매트릭스 재검증 세션 (같은 날 네 번째, "모두 진행"): 직전 세션이 columnGap + SCI 토글만 끝낸 것을 이어받아 lcdHeight + portraitGap도 같이 수정. ① 1차 매트릭스(`172dd9e` 시점) 결과: SCI 토글 ✅ 완전 회복(모든 sci 캡처 sci_key≥3), 그러나 columnGap 26→28 FAIL — 원인은 매트릭스가 APK 빌드 단계를 갖지 않고 기존 APK 그대로 사용해서 binding 변경 미반영(PowerShell 변경만 적용됨). ② 추가 코드 수정 `b24e30f`: `PortraitDisplayHeight`/`LandscapeDisplayHeight`의 `Math.Max(baseline, baseline*ScaleY)` 제거 — 작은 화면(ScaleY<1)에서 LCD가 화면 비율을 깨고 baseline 크기를 그대로 유지하던 회귀(사용자가 시각으로 "lowend LCD가 baseline보다 크다" 발견한 것과 정확히 일치)를 비율 일치로 변경. `PortraitGap`도 4.0 고정에서 baseline 측정값 3.8(`PortraitKeypadRowGapDp`)로 변경. keyHeight는 lcdHeight 변경 효과로 자동 부분 개선 기대. ③ 테스트 갱신: `LandscapeToolbarSizingFollowsS22ScaleY`의 LandscapeDisplayHeight 단언을 비율 적용 값으로 변경. 69/69 PASS. ④ Debug x64 APK 재빌드 후 최종 매트릭스 재실행으로 모든 수정(columnGap + SCI + lcdHeight + portraitGap) 한 번에 검증. 잔여 메트릭(rowGap 19건 KeypadGrid 내부 fixed row, keyWidth 9건 큰 화면 정책)은 큰 회귀 위험으로 다음 세션 백로그. 커밋 5개: `0bcfabf`, `34ff220`, `172dd9e`, `8e183ef`, `b24e30f`.

2026-05-29 Claude columnGap 비율 적용 + SCI 토글 locale 회귀 수정 세션 (같은 날 세 번째 세션): 직전 세션이 발견한 28건 비율 편차 FAIL 중 가장 큰 영향(26건)인 `columnGapOverKeyWidth` 메트릭을 코드 수정으로 해결. ① `S22UltraSizing`에 PortraitKeypadColumnGapDp=3.8 / LandscapeKeypadColumnGapDp=8.0 등 baseline 측정값 상수 추가. ② `MainViewModel`에 PortraitKeypadColumnGap, LandscapeKeypadColumnGap (각각 ScaleX 적용) 속성 추가. ③ `MainPage.xaml`의 KeypadGrid / LandscapeBasicKeypadGrid / LandscapeScientificKeypadGrid / LandscapeScientificMainRows / PortraitScientificPanel 5곳 ColumnSpacing을 고정값에서 binding으로 전환. ④ VSM Setter에 박혀 있던 redundant `ColumnSpacing="4"` 2건 제거 (기본 binding이 자동 처리하도록). ⑤ 부수 발견: SCI 토글 실패(매 sci 캡처 키 2개)가 한국어 통일 회귀임을 정확히 짚음 — `Tap-SciToggle`이 영어 `content-desc="Toggle scientific functions"`로만 매칭해 ko-KR `"공학용 함수 켜기/끄기"`로 바뀐 뒤 토글 실패. resource-id(*:id/Toolbar_Sci) 기반으로 변경 + 영어/한국어 content-desc fallback. ⑥ 테스트 갱신: MainPageXamlTests의 ColumnSpacing 정확값 단언 변경 + `UPDATE_BASELINE_SNAPSHOT=1`로 BaselineSnapshot.json 재생성. 관련 단위 테스트 69/69 PASS. 커밋 `172dd9e`. 매트릭스 재검증은 다음 세션(rowGap/keyHeight/lcdHeight 수정과 묶어서).

2026-05-29 Claude 비율 비교 워크플로 표준화 + 전체 매트릭스 검증 세션: 같은 날 두 번째 세션. 직전 세션이 만든 비율 편차 게이트 + Extract-CalcUpscalePair 도구를 끝까지 자동화/표준화하고, 새 매트릭스를 돌려 end-to-end 검증했다. ① Step 1 — AVD 한국어 통일: `Capture-AndroidDeviceMatrix.ps1`이 APK install 직후 `cmd locale set-app-locales --user current com.seongji.retroscicalc --locales ko-KR`을 자동 호출. `-prop persist.sys.locale`, `settings put system_locales` 모두 시스템 UI에는 영향 없지만 LocaleManager 호출은 우리 앱만 깔끔히 ko-KR로 강제 (확인: emulator-5554에서 `text="기록"/"메모"/"설정"` 모두 한글 표시). ② Step 2 — Extract-CalcUpscalePair 자동화: `Analyze-AndroidDeviceMatrix.ps1`에 `-BaselineRatiosPath` 주면 분석 끝에 `upscale-pairs/`를 자동 생성. `Capture-AndroidDeviceMatrix.ps1`이 Analyze 호출 시 baseline-ratios가 있으면 자동으로 같이 넘기도록 통합. ③ Step 3 — SSOT/스킬: `emulator-loop.md` 9.8.0/9.8.2 신설, `android-ui-visual-qa` 스킬에 upscale-pairs 비교 절차 추가(.claude + .codex). ④ 전체 매트릭스 검증: 41.9분, 9 OK, 한국어 라벨 캡처 OK. 다만 SCI sci 모드에서 SCI 토글 실패로 sci 키가 2개만 보임(원인 미상, 백로그 등록). ⑤ 메트릭 정리: `lcdToFirstOverRowGap` baseline 1.105가 측정 노이즈라 정책상 1.0 코드와 불일치 → 메트릭 제거(28건 → 18건 감소 효과 + 정책 단순화). ⑥ 28건 잔여 FAIL 분석: `columnGapOverKeyWidth` 26건이 가장 영향 큼(KeypadGrid의 ColumnSpacing이 portrait 4/landscape 6 고정값, scaleX 미적용이 근본 원인). 코드 수정은 매트릭스 재검증 비용 때문에 다음 세션으로 위임. 커밋 `0bcfabf`로 게이트 + 워크플로 통합.

2026-05-29 Claude baseline 비율 비교 게이트 도입 세션: 사용자가 "다른 해상도 PNG 두 장이 같은 디자인이면 동일이라고 판정해야 한다"는 요청을 했다. 1차로 SSIM 기반 비교(`compare_ssim.py` + `Compare-PngScaled.ps1`)를 시도했으나 32건 dry-run에서 SSIM이 0.49~0.86 범위에 머물러 임계값(0.98)을 어떤 식으로 조정해도 의미 없음을 확인했다. 원인은 우리 정책 자체가 `scaleX≠scaleY`로 의도적 비율 차이를 만들어 SSIM이 본질적으로 적합하지 않은 것 + baseline(실기기)와 current(AVD)의 환경 차이. SSIM 도구는 삭제하고 폐기 경위만 `docs/quality/ui-evidence/2026-05-29/ssim-baseline-rollout.md`에 기록했다. 2차로 사용자 의도("동일 X/Y 비율로 만들어 놓고 각 모듈별 사이즈 비교")에 맞춰 무차원 비율 메트릭 비교로 전환: `Calculate-BaselineRatios.ps1`로 baseline 4슬롯의 비율(`lcdWidthRatio` 0.931, `keyWidthRatio` 0.225 등 8개 메트릭)을 추출해 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/baseline-ratios.json`에 저장. `Analyze-AndroidDeviceMatrix.ps1`에 `-BaselineRatiosPath` 옵션을 추가해 capture별 비율 편차 verdict를 자동 합산(PASS≤3%, WARN≤7%, FAIL>7%, 엄격). 수동 검토용 `Compare-LayoutRatio.ps1` 별도 작성. 2026-05-28 evidence dry-run 결과 32건 모두 비율 편차 FAIL — 사용자가 임계값 7%를 유지하고 코드 수정으로 통과시키기로 결정. `baseline-ratio-compare` 스킬(.claude + .codex)을 만들고 `android-ui-visual-qa` 스킬은 픽셀 동일 확인(같은 환경 한정) 분담으로 좁혔다. `CLAUDE.md`/`AGENTS.md` 라우팅 + `docs/agents/emulator-loop.md` 9.8.1절에 임계값 SSOT 명시.

2026-05-29 Codex current-code evidence 재생성 세션: 사용자 요청 "만들어"에 따라 현재 커밋 `4539975` 기준 Debug x64 APK를 새로 빌드하고 전체 Android device matrix를 다시 캡처했다. 새 evidence는 `docs/quality/ui-evidence/2026-05-29/`이며, runlog 기준 지원 캡처 32개 PASS, 정책상 미지원 8개, failed 0, OK 9, 총 44.4분이다. PNG는 최신 runlog의 최종 32장만 남아 있고, high-risk 원본 PNG(lowend/S22/Fold outer/Fold inner/Tab)를 직접 확인해 LCD clipping, 버튼/라벨 clipping, Fold inner 라벨 문제 재발이 없음을 확인했다.

2026-05-29 Codex 모델 호환성 베타 마감 세션: Fold inner 라벨 clipping 수정 후, 사용자 지적에 따라 corner radius와 shadow offset/radius도 S22 기준값 × `ScaleUniform = min(scaleX, scaleY)` 바인딩으로 전환했다. strict 룰은 `AGENTS.md`/`CLAUDE.md`/`docs/agents/emulator-loop.md`/Codex·Claude Android 스킬에 박아 두었고, `MainViewModelTests`에 radius/shadow uniform scale 회귀 테스트를 추가했다. targeted tests 88/88 PASS. 2026-05-28 최종 전체 matrix는 `20:46` 자동 분석 기준 지원 캡처 32개 PASS, 정책상 미지원 8개이며, evidence PNG는 최신 runlog 기준 32장만 남긴 상태다.

2026-05-28 Codex A/C gap 강제 룰 구현 세션: 사용자가 `프레임 상단 A / LCD / C / 버튼행... / A / 프레임 하단` 규칙을 강한 룰로 박으라고 요청했다. `AGENTS.md`, `CLAUDE.md`, `docs/agents/emulator-loop.md`, Codex/Claude Android 스킬에 LCD 외곽 기준, shadow 제외 버튼 본체 기준, `LCD→첫 버튼=C`, row/column gap scale, 상하 A gap 숫자 게이트를 명시했다. `Analyze-AndroidDeviceMatrix.ps1`에 `A/C gap` 자동 판정을 추가했고, landscape XAML 구조를 `Grid.Row=1`, `RowSpan=6`, 첫 내부 gap `0`, top margin `-2dp`로 정리해 S22/Pixel/전체 매트릭스에서 `LCD-C`가 대표 `C`와 맞도록 수정했다. Fold/Tablet 캡처 stale 원인은 `Deploy-AndCapture.ps1` 호출에 `-DeviceSerial`이 없어 다중 emulator 상태에서 캡처가 실패한 것이어서 `Capture-AndroidDeviceMatrix.ps1`도 수정했다. 최종 전체 matrix는 `2026-05-28T17:05:18+09:00` 기준 `Overall: PASS`, 지원 캡처 32개 PASS, 정책상 미지원 8개다.

2026-05-28 Codex 전체 모델 재수정/재검증 세션: 사용자가 "지금 기준으로 다시 모든 폰에 대해서 캡쳐하고 수정하고 해서 완료"를 요청했다. 앱 코드를 실제 scale 룰에 맞게 수정해 계산기 외곽/LCD/버튼 테두리와 divider는 `ScaleUniform = min(scaleX, scaleY)`, LCD/버튼/toolbar 폰트는 해당 영역/행 크기 비율을 따르도록 바꿨다. `DisplayPanel`의 portrait/landscape `HeightRequest`를 VSM 고정값에서 VM 바인딩으로 전환했고, LCD 내부 row도 `LcdContentScale`과 `ScaledDividerThickness`를 적용하도록 재계산한다. Debug x64 APK 명시 빌드 후 전체 매트릭스를 재실행했으며 `docs/quality/ui-evidence/2026-05-28/android-device-matrix-analysis.md` 기준 총평 `PASS`, 지원 캡처 32개 PASS, 정책상 미지원 8개, WARN/FAIL/누락 0이다. 최신 APK SHA-256은 `A5C5FF887FEDAEEBFFD8DEAF59380B4E5991FDEC688AF16BF5975F987EE207A1`.

2026-05-28 Codex Android font scale 룰 수정 세션: 사용자가 "폰트는 LCD 창 크기나 버튼크기가 줄거나 커짐에 따라서 폰트 사이즈는 비례해서 증감"되어야 한다고 정정했다. `AGENTS.md`, `CLAUDE.md`, `docs/agents/emulator-loop.md`, Codex/Claude의 Android 스킬을 갱신해 LCD 결과/수식 폰트는 LCD 영역 높이 비율, 버튼/toolbar/scientific key 폰트는 해당 버튼 행 높이 비율로 증감해야 한다고 명시했다. glyph를 가로로 늘리는 것은 계속 금지하며, 폭 제한 clamp는 clipping 방지용 예외로만 허용한다.

2026-05-28 Codex Android scale 룰 수정 세션: 사용자가 "버튼/외곽 테두리 두께도 `min(scaleX, scaleY)`로 해야지 룰을 수정해"라고 확정했다. `AGENTS.md`, `CLAUDE.md`, `docs/agents/emulator-loop.md`, Codex/Claude의 `android-ui-visual-qa`/`android-emulator-fast-loop` 스킬을 모두 갱신해 계산기 외곽/LCD/버튼 테두리와 divider 선 굵기는 S22 기준값에 `scaleUniform = min(scaleX, scaleY)`를 곱하는 등방 스케일 정책으로 바꿨다. 영역/좌표/간격은 기존처럼 `scaleX`/`scaleY`를 따르며, radius/shadow는 등방 형상만 허용한다.

2026-05-28 Codex lowend landscape 분석 세션: 사용자가 `device-lowend-compact-basic-221012-current.png`, `device-lowend-compact-sci-220957-current.png`가 S22 baseline의 X/Y PNG scale 기준을 적용했는지 물었다. 확인 결과 두 캡처는 자동 게이트상 `PASS`지만, 코드상 모든 요소가 baseline X/Y로 스케일되는 구조는 아니다. `ScaleContext`는 S22 기준 `scaleX/scaleY/min`을 계산하고 landscape display height/font 일부는 `scaleY`를 쓰지만, LCD/외곽/button border thickness, radius, shadow, 다수 gap/spacing은 고정 dp 또는 star grid로 남아 있다. 특히 LCD frame `StrokeThickness=8`, inner `1.5`, button `BorderWidth` 리소스는 `min(scaleX, scaleY)` 바인딩이 아니다.

2026-05-28 Codex evidence 정리 세션: 사용자 요청으로 `docs/quality/ui-evidence/2026-05-27/`에서 마지막 전체 매트릭스 캡처 세트만 남기고 이전 중간 캡처/분석/백업 디렉터리를 삭제했다. 남은 구성은 PNG 32개, `*.meta.json` 32개, `*-uidump.xml` 32개, 최종 리포트 5개(`all-model-final-verification-2241.md`, `android-device-matrix-analysis.*`, `android-device-matrix-report.md`, `android-device-matrix-runlog.json`)이며 하위 디렉터리는 0개다.

2026-05-27 Codex 전체 모델 최종 검증/수정 세션: 사용자가 "나머지 기종 모두 캡처 후 baseline과 정밀 비교, 필요 시 코드 수정"을 요청했다. 전체 매트릭스 최초 실행은 자동 `PASS`였지만 수동 PNG 검토에서 `pixel_7a_compact basic portrait` 버튼 본체가 4.3dp로 얇게 찌그러진 문제를 발견했다. 자동 분석 스크립트에 `keyMinHeightDp < 20` FAIL 게이트를 추가했고, `MainPage.xaml.cs`는 portrait row 계산을 `CalculatorContent.Height` 자기참조 대신 `CalculatorContentHost.Height` 기준으로 바꿨으며 초기 row 재시도 기준도 20dp/20회로 강화했다. Debug x64 APK를 명시 재빌드한 뒤 전체 matrix를 재실행했고, 최종 결과는 `Overall: PASS`, 지원 캡처 32개 PASS, WARN/FAIL/누락 0, 정책상 미지원 8이다. 최종 보고서는 `docs/quality/ui-evidence/2026-05-27/all-model-final-verification-2241.md`, 최신 자동 분석은 `android-device-matrix-analysis.md`, 최신 APK SHA-256은 `894467091322660E049714003EA94D0038A7AADF7ACC133F62EE69C64B50535A`.

2026-05-27 Codex 실기기 baseline 갱신/재확인/회전 회귀 수정 세션: 사용자 요청으로 현재 코드를 갤럭시 S22 Ultra 실기기(`R5CT21P7QQA`)에 Debug ARM64 embedded APK로 설치/실행한 뒤, `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/` baseline PNG 18장/XML 7개를 같은 폰 캡처로 덮어썼다. 갱신 전 원본은 `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-170006/`에 백업했고, 리포트는 `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-refresh-report.md`에 남겼다. 첫 캡처 중 landscape SCI에 수신전화 팝업이 끼어든 것을 발견해 폐기/재캡처했고, 개인정보가 들어간 중간 백업 폴더는 삭제했다. 이후 사용자가 "세로가 망가졌다"고 지적해 실기기 세로 Basic/SCI를 재캡처(`galaxy-current-portrait-after-baseline-refresh-173315-current.png`, `galaxy-current-portrait-sci-after-baseline-refresh-173406-current.png`)했고, 원인은 `MainPage.xaml.cs`의 세로 equal-row 계산이 `CalculatorToolbarRow`까지 키패드 행과 같은 높이로 강제해 `SCI`/툴바 행이 126px→166px으로 커진 것임을 확인했다. 추가로 사용자가 "처음 세로는 괜찮은데 가로 갔다가 다시 세로로 오면 찌그러진다"고 정정했고, 문제 캡처 `docs/quality/ui-evidence/2026-05-27/galaxy-portrait-after-landscape-regression-190822-current.png`를 저장했다. 이 캡처는 버튼 row들이 얇은 줄처럼 눌리고 하단이 크게 비는 회전 회귀다. 수정: `ApplyCalculatorContentRows()`가 portrait에서 비정상적으로 작은 `CalculatorContent.Height`로 row를 확정하지 않게 `IsUsablePortraitContentHeight()` guard와 `DispatchDelayed` 재계산을 추가했다. 테스트 57/57 PASS, 실기기 새 APK 설치 완료. 검증 캡처: 초기 세로 `galaxy-fix-initial-portrait-191430-current.png`, 가로 왕복 후 강제 portrait 복귀 `galaxy-fix-after-forced-portrait-return-191604-current.png`에서 찌그러짐 사라짐. 단 현재 2026-05-27 baseline은 수정 전 상태로 갱신된 파일이라 최종 승인 전 기준으로 보지 말고, 수정 후 다시 갱신해야 한다.

2026-05-27 Codex 세로/가로 버튼 행 균등화 후속 세션: 사용자 최종 기준을 "세로/가로, Basic/SCI 모두 모드 안의 버튼 행 높이는 동일, `=` span만 예외, 모든 행 사이 gap은 C, LCD-툴바/SCI 간도 C, shadow 제외"로 확정했다. 세로 `CalculatorContent`에 남아 있던 `RowSpacing=4`가 명시 gap row에 추가로 더해지는 원인을 제거했고, `PortraitFrameSafetyInsetDp=40`이 하단 A를 과하게 비우는 원인이라 0으로 되돌렸다. `MainPageXamlTests|MainViewModelTests|XamlBaselineSnapshotTests` 57/57 PASS, `emulator-5554`에 Debug x64 embedded APK 재빌드/설치/실행 완료. 최신 확인 캡처는 `portrait-equal-rows-basic-frame-inset0-144431-current.png`, `portrait-equal-rows-sci-frame-inset0-144433-current.png`; 확인 후 에뮬레이터는 Basic 화면으로 되돌려 둠.

2026-05-27 Codex 가로모드 재확인 세션: 사용자가 세로는 OK라 하고 가로를 캡처/보고하라고 요청했다. 현재 설치된 APK 그대로 `emulator-5554`에서 landscape Basic/SCI를 캡처했고, 파일은 `docs/quality/ui-evidence/2026-05-27/landscape-gap-row-basic-check-151812-current.png`, `landscape-gap-row-sci-check-151814-current.png`. 첫 보고에서는 "LCD 아래도 C gap 구조"라고 표현했으나, 사용자 지적 후 재측정한 결과 이는 부정확했다. shadow 제외 LCD 본체 하단 기준으로 LCD↔첫 버튼 본체 간격은 약 34px, 버튼 행 사이 C는 약 19~20px라 동일 C가 아니다. 코드상 원인은 landscape에서 `CalculatorDisplayGapRow.Height = new GridLength(1, GridUnitType.Star)`로 LCD와 button grid 사이가 가변 spacer이고, `LandscapeBasicKeypadGrid`/`LandscapeScientificKeypadGrid`의 `6,*` row gap은 버튼 grid 내부 C만 제어하기 때문. 확인 후 에뮬레이터는 landscape Basic 화면으로 돌려 둠.

2026-05-27 Codex 가로/세로 gap 보정 세션: 사용자 요청으로 코드 수정 후 세로/가로를 다시 확인했다. landscape에서 LCD shadow 제외 본체 하단↔첫 버튼 본체 상단 gap이 버튼 행 사이 C보다 컸던 문제를 `LandscapeBasicKeypadGrid`/`LandscapeScientificKeypadGrid` margin `0,-4,0,0` 보정으로 줄였다. 테스트 `MainPageXamlTests|MainViewModelTests|XamlBaselineSnapshotTests` 57/57 PASS. visible `Deploy-AndCapture -Both`는 회전 중 SCI 상태가 기본값으로 돌아가는 제한이 있어 최종 4상태 판정은 `Capture-AndroidDeviceMatrix.ps1 -Slugs galaxy_s22_ultra_user -IncludeBaseline`로 수행했고 Overall PASS. 최신 증거: portrait Basic `device-galaxy-s22-ultra-user-basic-155405-current.png`, portrait SCI `device-galaxy-s22-ultra-user-sci-155421-current.png`, landscape Basic `device-galaxy-s22-ultra-user-basic-155452-current.png`, landscape SCI `device-galaxy-s22-ultra-user-sci-155438-current.png`. landscape 대표 측정에서 LCD 본체 하단 y≈441, 첫 버튼 본체 상단 y≈462, gap≈20px로 버튼 행 사이 C(대표 19~24px)와 맞는 수준.

2026-05-27 Codex 가로모드 scaleY/동일높이 수정 세션: 사용자가 lowend landscape에서 `SCI` 버튼 행이 숫자키 대비 약 2배로 보인다고 지적해 S22 baseline/current uidump와 비교했다. S22 baseline은 `SCI/7` 높이 비율 약 1.16배인데 lowend current는 1.80배라 scaleY 관점에서 문제로 판정했다. 첫 수정은 가로 `Display=120`, `Toolbar=36`, toolbar font를 `S22UltraSizing` 기준값 + `ScaleY`로 이동했지만, 사용자가 "코드상 모든 버튼 동일 높이냐"고 재확인해 Basic landscape 구조 자체를 고쳤다. `LandscapeFunctionPanel` 별도 toolbar 행은 숨기고, `LandscapeBasicKeypadGrid`를 18열/5행 `*` grid로 바꿔 첫 행에 `SCI/DEG/HIST/MEMO/SET/()/xʸ/√/π`, 나머지 4행에 숫자/연산 키를 둔다. `=`만 2행 span이고 나머지는 같은 parent grid row 높이를 공유한다. 관련 테스트 56/56 PASS, snapshot 갱신 완료. S22-like visible emulator(`CalcPreview_Pixel6Pro`, 1080x2340/420dpi, `emulator-5554`)에 Debug embedded APK를 빌드/설치/실행했고, landscape 캡처 `docs/quality/ui-evidence/2026-05-27/s22-unified-landscape-height-060058-landscape.png`를 남겼다.

2026-05-26 Codex 전체 모델 검증 세션: `Capture-AndroidDeviceMatrix.ps1 -IncludeBaseline`로 전체 모델 매트릭스를 다시 실행했다. 35.3분, 지원 모델 9개 OK, 실패 0, 전체 `PASS`. 최신 캡처는 18:12~18:44 timestamp(`lowend_compact` 181240 등)이며, `zflip6_cover_square`는 정책상 미지원, Fold outer/inner landscape도 정책상 미지원이다. 숫자 게이트는 모든 지원 캡처 PASS이고, 대표 PNG 시각 확인에서 lowend toolbar 과점유, Fold/Tablet split 부활, SCI+ 누락, LCD clipping은 보이지 않았다. 보고서는 `docs/quality/ui-evidence/2026-05-26/all-model-scale-verification-1845.md`에 남겼다.

2026-05-26 Codex baseline 갱신 세션: 사용자가 실기기 갤럭시에서 확인 후 기존 S22 baseline 전체 갱신을 요청해 `R5CT21P7QQA`에서 현재 Debug ARM64 APK 기준으로 baseline PNG 18장과 UI XML 7개를 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`에 덮어썼다. 갱신 전 파일은 `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-before-refresh-174641/`에 백업했고, 비교 보고서는 `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-refresh-report.md`에 남겼다. PNG 18장 모두 변경됐고, 메인 4장은 23~37% diff, 도구 페이지는 대부분 0.4~1%대 diff다.

2026-05-26 Codex 수정 세션: 사용자가 `device-lowend-compact-basic-113554-current.png`의 `SCI` 버튼이 비율대로 줄지 않는다고 지적해 portrait toolbar(`SCI`/`DEG`/`HIST`/`MEMO`/`SET`) 높이와 폰트를 S22 기준 `ScaleY`에 태웠다. lowend 최신 캡처에서 `SCI`는 기존 48dp 고정 높이에서 약 37.5dp로 내려갔고, 폭은 기존처럼 5분할 툴바 폭을 유지한다. 중간에 `Grid.RowDefinitions` 문자열 바인딩 시도가 Android 런타임 레이아웃을 깨뜨려 폐기했고, named `RowDefinition` + code-behind `GridLength` 적용으로 확정했다. 테스트 34/34 PASS, Debug x64 publish 성공, `lowend_compact` + `galaxy_s22_ultra_user` subset 매트릭스 최신 행은 모두 PASS다.

2026-05-26 Codex 수정 세션: Fold/Tablet 룰 위반을 코드로 수정했다. `LargeScreen`/`LargeLandscape`에서 오른쪽 `LargeScreenSidePanel`을 끄고, `LargeScreenHost`/`CalculatorShell`을 `Fill`로 바꿔 큰 화면에서 계산기 본체가 가용 폭을 쓰도록 했다. landscape LCD 결과 오른쪽 패딩을 `8dp`로 복구했고, Fold inner처럼 system bar 때문에 앱 영역이 near-square인 큰 화면은 portrait 레이아웃으로 남기도록 `MainViewModel.SetViewportSize` ratio 정책을 추가했다. 최종 subset 재캡처 `zfold7_inner_split` + `tab_s9_tablet`는 최신 행 기준 모두 PASS/UNSUPPORTED 정책값이며 split 패널은 사라졌다.

2026-05-26 Codex QA 확인: 사용자가 [docs/quality/ui-evidence/2026-05-26/](../quality/ui-evidence/2026-05-26/) 캡처가 Fold/Tablet 룰에 맞는지 물어 숫자 분석과 PNG를 확인했다. `android-device-matrix-analysis.md` 전체 총평은 FAIL. Fold/Tablet 관점에서는 `zfold7_outer_narrow` portrait는 PASS이고 landscape 미지원 표기도 맞지만, `zfold7_inner_split` portrait는 LCD 패딩 2.1dp WARN이며 캡처에 오른쪽 `HIST/MEMO` 패널이 보여 split 금지 룰 위반이다. `tab_s9_tablet` portrait는 숫자상 PASS지만 landscape Basic/SCI는 LCD 패딩 1.2dp FAIL이고 오른쪽 `HIST/MEMO` 패널이 보여 Tablet split 금지 룰 위반이다.

2026-05-26 Claude 후속 세션: 메모리 행 흡수 리팩토링(`bef5541`)이 다른 폼팩터를 망가뜨리지 않았는지 확인하기 위해 8개 AVD(lowend/pixel_7a/pixel_8/s22_ultra 제외/s24_dense/xperia/zfold_outer/zfold_inner/tab_s9) 전수 매트릭스 캡처를 35.2분 동안 실행. 28/28 캡처 OK, WARN/누락/실패 모델 0. 2026-05-24 매트릭스(흡수 전)와 비교한 결과 **세로모드 LCD 패딩과 키 최소 크기가 광범위하게 개선됨**(예: pixel_7a basic portrait LCD 0dp→8dp, 키 81.7×32→73×50.7). 즉 메모리 흡수 회귀는 없고 오히려 개선됨. 가로모드 LCD 패딩 1.2~1.9dp FAIL은 5월 24일에도 동일했던 **pre-existing 문제**라 이번 작업과 무관. 단 `zfold7_inner_split` portrait LCD 패딩이 7.7dp(PASS) → 2.1dp(WARN)로 좁아진 한 건은 잠재 회귀 후보로 별도 조사 권장.

## 현재 상태

- 브랜치: `feat/observability-smoke` (push 안 됨, 로컬 only)
- **최신 완료 상태(authoritative, 2026-06-01 재설계 후): S22 baseline 재설계 검증·커밋 완료** — 커밋 `2c63585`. 재설계 Debug x64 APK로 **전체 15종 매트릭스(56.2분, 14 OK/0 fail)**, evidence `docs/quality/ui-evidence/2026-06-01/`, 총평 FAIL이나 **지원 52건 PASS 17/WARN 14/FAIL 21 = 06-01 재분석 동일(게이트 회귀 중립)**. galaxy_s22_ultra_user 4캡처 전부 PASS(A gap 8.8/8.4). 잔여 FAIL 21건 전부 기존 백로그(★0/★1/★2)·신규 회귀 0. 타깃 70/70·전체 223 PASS/3 FAIL(기존 ThemeService 무관). **재설계가 S22 기준 디자인 자체를 바꿨고 게이트 통과 → 물리 baseline-ratios와 정합. 단 물리 S22 baseline PNG 재캡처는 폰 미연결로 미수행(필요 시 다음 세션).** (updated: 2026-06-01, by Claude, commit 2c63585)
- **콤마 결과 꺼짐/잘림 = 코드 수정 + S22 baseline 재설정 모두 완료(콤마 이슈 완결)**: `MauiProgram.cs` `LabelHandler.Mapper`(Lcd_Result, `SetIncludeFontPadding(false)`+`FallbackLineSpacing=false`, API28 가드) 커밋 `6b402d7`. 실기기 R5CT21P7QQA에 수정 ARM64 설치(06-01 08:21) 후 baseline을 콤마 숫자(999,999,999) 기준으로 재캡처 — main-basic/sci 세로·가로 안 꺼짐/안 잘림 확인, ratios는 매트릭스 operative와 일치(stale acca857 교정). baseline 커밋 별도. (updated: 2026-06-01, by Claude)
- 워킹트리 정리됨: 세션-전 baseline 잔여 25파일(깨진 2MB 2장 포함)은 `git checkout`로 acca857 복원 후 깨끗이 재캡처해 해소. 단 17:43 subset 회귀 매트릭스가 `android-device-matrix-{analysis,report,runlog}`를 **5기종 subset으로 덮어씀** — 15:31 전체 매트릭스(지원 52: PASS 7/WARN 11/FAIL 34) 수치는 직전 세션 요약 프로즈에만 남아 있음(잔여 layout 백로그 ★0/★1/★2 참조).
- **최신 완료 상태(authoritative, 2026-05-31 15:31)**: 현 코드 APK(미커밋 4파일 수정 반영, 13:33 빌드)로 **전체 15종 매트릭스** 재검증 완료. Evidence `docs/quality/ui-evidence/2026-05-31/`, 총평 **FAIL**, **지원 52건 중 PASS 7 / WARN 11 / FAIL 34 / 미지원 8**(05-30 39 FAIL→34, 2 PASS→7로 소폭 개선). 잔여 클러스터: columnGap/rowGap 비율(최다, tab portrait 25.7%·lowend 17.85%·zfold-outer 13%), 가로/16:9 LCD 결과 텍스트 패딩 붕괴(classic_16x9 세로 pad0 포함), legacy_mdpi top/bottom A 비대칭(10.5~11.1%), **zfold7_inner_split 펼친 내부화면 레이아웃 붕괴(300%+) 신규 최악**, xperia/midrange 가로 LCD-A↔A 불일치. 무결점은 pixel_8_standard뿐. 코드 변경 없음(검증만). (updated: 2026-05-31, by Claude, commit d894f9b)
- 최신 baseline 재설계 논의: A gap을 현재 약 13dp에서 outer/inner shell 간격 8dp 수준으로 줄이면 LCD/버튼 크기에 여유를 돌릴 수 있다. landscape `Column gap` 8dp, `Row C gap` 6dp는 portrait 3.8dp보다 넓어 새 baseline 정책에서 재정의 후보다. LCD “테두리 두께”는 코드상 stroke 등방 적용과 사용자가 보는 검은 bezel 시각 두께를 구분해 검증해야 한다.
- 최신 로컬 용어 PNG: `docs/agents/ui-layout-terminology-portrait.png`, `docs/agents/ui-layout-terminology-landscape.png`를 생성했고, `docs/agents/ui-layout-terminology.md`에서 바로 연결한다. `.gitignore`에는 이 두 문서용 PNG가 `*.png` 전역 ignore에 묻히지 않도록 `!docs/agents/ui-layout-terminology-*.png` 예외를 추가했다.
- 최신 로컬 용어 변경: `docs/agents/ui-layout-terminology.md`가 계산기 UI 디자인 용어 SSOT다. `테두리`, `LCD`, `간격`, `버튼`은 단독으로 쓰지 않고 `Outer shell stroke`, `LCD outer frame`, `LCD stroke`, `Button body`, `A gap`, `C gap`, `Column gap` 등으로 구체화한다. 이 링크는 AGENTS/CLAUDE, emulator-loop, Codex/Claude visual QA 스킬에 연결되어 있다.
- 최신 로컬 안전룰 변경: `adb -e` 금지 룰을 SSOT/진입점/양쪽 Android 스킬/프로젝트 메모리에 추가했고, 자동 정리까지 강화했다. 매트릭스 캡처는 시작 전 기존 emulator serial을 자동 종료하고, 단일 visible 루프는 `-DeviceSerial`이 없을 때 stale `DeviceMatrix_*` AVD를 자동 종료한다. 그래도 일반 visible emulator가 2대 이상 남으면 임의 선택하지 않고 serial을 명시한다.
- 최신 A/C gap 정책 변경: `LCD outer frame bottom → first Button body top`은 더 이상 C가 아니라 A다. 세로 S22 Basic은 최신 캡처에서 PASS이나, 가로는 top/bottom A 불균형이 남아 있어 baseline-ready가 아니다.
- 최신 커밋: `d894f9b` (`docs: 계산기 UI 용어 SSOT + 용어 PNG 2장 + adb -e 금지 룰 동기화`), `4a1df68` (`docs: inset uniform·보고 무결성 정책 동기화 …`), `acca857` (`feat(qa): LCD 내부·inset 등방 게이트 …`), `c726ea7` (`fix(mobile): LCD 내부 스케일·frame band inset 등방화`). (push 안 됨)
- 워킹 트리 상태: 2026-05-31 Codex의 용어 SSOT/PNG + adb -e 금지 룰 작업을 `d894f9b`로 커밋해 추적 파일 트리는 깨끗하다. 남은 미추적은 `.claude/settings.local.json`, `.claude/scheduled_tasks.lock` 로컬 파일과 `docs/quality/ui-evidence/2026-05-25`·`2026-05-26` evidence 산출물뿐이며, 요청 없으면 커밋 대상이 아니다.
- 최신 완료 상태: 2026-05-30~31 현재 코드로 Debug x64 APK 빌드 후 **전체 15종 매트릭스** 재검증. Evidence 폴더 `docs/quality/ui-evidence/2026-05-30/`, 총평 `FAIL`, **2 PASS / 11 WARN / 39 FAIL / 8 미지원**(지원 52). inset 등방 `lcdInsetLeftOverTopInset` 전 기기 1.0, A/C gap 전 기기 PASS(무회귀). 주요 잔여: `columnGapOverKeyWidth`(가로 전 기기 8~13%, S22 가로도 FAIL), `classic_16x9` 짧은 LCD 결과 텍스트 클리핑(`lcd`=FAIL pad0), `rowGapOverKeyHeight`(SCI/가로), `zfold7_outer_narrow` 미니히스토리/resultTop.
- 최신 Debug x64 APK: `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.seongji.retroscicalc-Signed.apk`, SHA-256 `2A2FFCFF06DB92A1...`(앞 16자).
- 보고 규칙(필수): 캡처 판정은 `Analyze-AndroidDeviceMatrix.ps1 -FailuresOnly`의 캡처별 전체 게이트 한 줄을 인용한다. `ratioDeviations`만 뽑는 부분추출 금지, `overall != PASS`인 캡처에 `양호/OK/클리핑 없음` 금지(보고 무결성 — `docs/solutions/ui-verification/analyzer-verdict-quotability-2026-05-30.md`).
- 최신 PNG 정리 상태: `docs/quality/ui-evidence/2026-05-29/`에는 runlog가 가리키는 최종 PNG 32장만 남아 있다. 2026-05-30 정리 확인 결과 `PngBefore=128`, `Kept=32`, `Deleted=96`, `PngAfter=32`, `MissingRunlogPng=0`.
- 최신 수동 시각 QA: 원본 해상도 기준으로 lowend compact 4장, S22 Ultra 4장, Z Fold outer 2장, Z Fold inner 2장, Tab S9 4장을 직접 확인했다. Fold inner `device-zfold7-inner-split-basic-111237-current.png`/`device-zfold7-inner-split-sci-111253-current.png`는 라벨 clipping 없이 통과했고, Tab S9 portrait의 LCD 상단 문구는 실제 clipping이 아니라 도트 폰트 표시 특성으로 판단했다.
- 최신 완료 상태: 2026-05-28 Fold inner 라벨 clipping 수정 후 전체 매트릭스 재실행 완료. 최신 자동 분석은 `docs/quality/ui-evidence/2026-05-28/android-device-matrix-analysis.md` 생성 `2026-05-28T20:46:22+09:00`, 총평 `PASS`, 지원 캡처 32개 PASS, 정책상 미지원 8개, WARN/FAIL/누락 0. 같은 날짜 PNG는 최신 runlog 기준 32장만 남긴 상태다.
- 최신 원인 점검: `OuterShellStrokeThickness`/`InnerShellStrokeThickness`/`DisplayFrameStrokeThickness`/`DisplayInnerStrokeThickness`/`KeyBorderWidth`/divider/corner radius/shadow offset/radius는 `ScaleUniform = min(scaleX, scaleY)` 적용 중. 텍스트에는 `ScaleX`/`CharacterSpacing` 적용이 없어 glyph 자체를 가로로 늘리는 코드는 없다.
- 최신 완료 상태: 2026-05-28 A/C gap 강제 룰 문서화, 자동 분석 게이트 추가, landscape `LCD-C` gap 구조 수정, stale capture 방지용 `-DeviceSerial` 전달 및 AVD 이름 기반 serial 선택 수정 완료.
- 최신 검증: targeted tests 86/86 PASS, 추가 script/XAML subset tests 39/39 PASS, Android Debug x64 build PASS. final serial-name patch 후 전체 matrix를 재실행했고 `docs/quality/ui-evidence/2026-05-28/android-device-matrix-analysis.md` 생성 `2026-05-28T18:07:07+09:00`, 총평 `PASS`, 지원 캡처 32개 PASS, 정책상 미지원 8개, WARN/FAIL/누락 0.
- 최신 전체 matrix 파일 예: `device-lowend-compact-basic-172757-current.png`, `device-galaxy-s22-ultra-user-basic-174314-current.png`, `device-zfold7-outer-narrow-basic-175708-current.png`, `device-zfold7-inner-split-basic-180125-current.png`, `device-tab-s9-tablet-basic-180546-current.png`.
- 최신 완료 상태: 2026-05-28 전체 모델 scale/font/border 코드 수정 및 전체 matrix 재검증 완료. 최신 자동 분석은 `docs/quality/ui-evidence/2026-05-28/android-device-matrix-analysis.md`, 리포트는 `docs/quality/ui-evidence/2026-05-28/android-device-matrix-report.md`, runlog는 `docs/quality/ui-evidence/2026-05-28/android-device-matrix-runlog.json`.
- 최신 matrix 결과: 생성 `2026-05-28T11:49:05+09:00`, 총평 `PASS`, 지원 캡처 32개 모두 PASS, `zflip6_cover_square` 4개와 Z Fold landscape 4개는 정책상 `UNSUPPORTED`, WARN/FAIL/누락 0.
- 최신 Debug x64 APK: `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.seongji.retroscicalc-Signed.apk`, SHA-256 `A5C5FF887FEDAEEBFFD8DEAF59380B4E5991FDEC688AF16BF5975F987EE207A1`.
- 최신 검증: targeted test 필터(`MainPageXamlTests|MainViewModelTests|XamlBaselineSnapshotTests|S22UltraSizingTests|ScaleContextTests|DisplayFormatterSanityTests|AgentLoopScriptTests`) 86/86 PASS. Android Debug x64 build PASS(단 XamlC `XC0022` 경고 14개). 전체 `dotnet test`는 220 PASS / 3 FAIL이며 실패 3건은 이번 UI scale 작업과 별개인 `ThemeServiceStartupTests`의 기존 ThemeService 기대값 문제다.
- 최신 구현 요약: `S22UltraSizing`에 S22 기준 stroke/font 상수를 추가했고, `MainViewModel`에 `ScaleUniform`, `LcdContentScale`, scaled stroke/font/display/gap 속성을 추가했다. `MainPage.xaml`/`App.xaml`은 고정 border/font/display height를 VM 바인딩으로 바꿨고, `MainPage.xaml.cs`는 portrait/landscape row와 LCD 내부 row를 scale 값으로 재계산한다.
- 현재 최신 작업: 전체 모델 최종 검증 후 코드 수정이 워킹 트리에 남아 있음. 주요 수정 파일은 `src/ScientificCalculator.Mobile/MainPage.xaml`, `src/ScientificCalculator.Mobile/MainPage.xaml.cs`, `scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1`, `tests/ScientificCalculator.Mobile.Tests/AgentLoopScriptTests.cs`, `docs/agents/project-memory.md`, `docs/agents/handoff.md`, `docs/quality/ui-evidence/2026-05-27/all-model-final-verification-2241.md`.
- 2026-05-28 룰 변경 구현 상태: 계산기 외곽/LCD/버튼 테두리와 divider 선 굵기는 `scaleUniform = min(scaleX, scaleY)` 바인딩으로 구현됨. 폰트도 LCD/버튼/toolbar 영역 크기 비율을 따르도록 주요 calculator path를 바인딩으로 전환함. 숨김 side panel처럼 캡처 경로가 아닌 XAML 고정 font는 남아 있을 수 있다.
- 최신 최종 matrix: 2026-05-27 22:41, 명령 `Capture-AndroidDeviceMatrix.ps1 -IncludeBaseline`, 전체 34.7분, OK 9, failed 0, 지원 캡처 32개 PASS, WARN/FAIL/누락 0, 정책상 미지원 8. 최신 분석/리포트는 `docs/quality/ui-evidence/2026-05-27/android-device-matrix-analysis.md`와 `android-device-matrix-report.md`.
- 2026-05-28 정리 후 `docs/quality/ui-evidence/2026-05-27/`에는 마지막 전체 매트릭스 캡처 세트만 남아 있다. 파일 수는 101개(PNG 32, meta 32, uidump 32, 최종 리포트/런로그 5)이고 하위 디렉터리는 없다.
- 최신 Debug x64 APK SHA-256: `894467091322660E049714003EA94D0038A7AADF7ACC133F62EE69C64B50535A`.
- 최근 커밋:
  - `ff86d14` fix(mobile): S22 기준 툴바 스케일과 실기기 baseline 고정
  - `89df348` docs(agents): 세션 간 인수인계 노트 + 백로그 SSOT 추가
  - `8d30b18` docs(agents): baseline 갱신 흐름 + 메모리 행 흡수 정책 SSOT 명문화
  - `bef5541` refactor(layout): 타기종 적용 준비 완료(메모리 버튼 별도 관리 안함)
- 워킹 트리: 수정 있음. Codex 변경: `src/ScientificCalculator.Mobile/MainPage.xaml`, `MainPage.xaml.cs`, `Services/S22UltraSizing.cs`, `ViewModels/MainViewModel.cs`, `tests/.../MainPageXamlTests.cs`, `tests/.../MainViewModelTests.cs`, `docs/agents/project-memory.md`, `docs/agents/handoff.md`. 기존 untracked evidence와 `.claude/*` 로컬 파일이 다수 남아 있음.
- 최신 Codex 추가 변경: 세로 explicit gap row 모델에서 `CalculatorContent RowSpacing=4` 잔여 setter를 0으로 변경, `PortraitFrameSafetyInsetDp=0`으로 하단 A 과다 여백 제거. `BaselineSnapshot.json`은 `UPDATE_BASELINE_SNAPSHOT=1`로 갱신됨.
- 이번 추가 변경: portrait toolbar에 이어 landscape `DisplayPanel` 높이와 toolbar font도 S22 기준 `ScaleY` 계산으로 이동했다. Basic landscape는 별도 toolbar row 대신 `LandscapeBasicKeypadGrid` 5행 동일 row 구조로 바꿔 `=` 제외 모든 Basic landscape 버튼이 같은 parent row 높이를 공유한다.
- 디바이스 상태:
  - 갤럭시 S22 Ultra (`R5CT21P7QQA`): 회전 복귀 찌그러짐 guard가 들어간 최신 Debug ARM64 embedded APK 설치/실행 완료. 최신 APK SHA-256은 `88840C576909AAB62A581C9B6B26427CE4892ED42E31958495C59E2ABDD6A92D`.
- AVD `CalcPreview_Pixel6Pro` (`emulator-5554`, 1080x2340/420dpi): 2026-05-27 최신 Debug x64 embedded APK 설치/실행 완료. 마지막 run은 `Deploy-AndCapture.ps1 -Action run -Target emulator -Configuration Debug`, build 122s, install 8.2s, launch 18.1s, Android `TotalTime=17088ms`, `WaitTime=17105ms`, fallback 없음. 이후 `Deploy-AndCapture.ps1 -Action capture -Target emulator -Label s22-unified-landscape-height -Both`로 landscape 캡처 저장.
  - 최신 실제 상태: 2026-05-27 14:44 `Deploy-AndCapture.ps1 -Action run -Target emulator -Configuration Debug` 재실행, build 95.4s, install 4.9s, launch 10.0s, Android `TotalTime=9089ms`, `WaitTime=9093ms`, fallback 없음. Basic/SCI portrait 캡처 후 `SCI+`를 다시 눌러 Basic 화면 상태로 둠.
  - 최신 가로 확인: 2026-05-27 15:18 landscape Basic/SCI 캡처 완료 후 `SCI+`를 눌러 landscape Basic 화면 상태로 둠.
  - AVD `DeviceMatrix_*` 나머지: 매트릭스 끝나면서 차례로 emu kill 됐다(스크립트가 알아서 종료). 다음 세션이 다시 깨우려면 `ANDROID_AVD_HOME=E:\workspace\TEST\.android-device-matrix`.
  - x64 Debug APK: 14:18경 Codex 수정 코드로 재빌드됨.
- 관련 테스트: `MainPageXamlTests` + `MainViewModelTests.PortraitToolbarSizingFollowsS22ScaleY`/`SetViewportSize*` + `XamlBaselineSnapshotTests` + `ScaleContextTests` 34/34 통과. Debug x64 APK publish 성공.
- 최신 수정 관련 테스트: `MainViewModelTests` + `MainPageXamlTests` + `XamlBaselineSnapshotTests` 필터 56/56 PASS.
- 최신 세로/가로 행 균등화 관련 테스트: `dotnet test tests\ScientificCalculator.Mobile.Tests\ScientificCalculator.Mobile.Tests.csproj --filter "MainPageXamlTests|MainViewModelTests|XamlBaselineSnapshotTests"` 57/57 PASS.
- 최신 toolbar subset 산출물:
  - `lowend_compact` latest: `device-lowend-compact-basic-170521-current.png`, `device-lowend-compact-sci-170538-current.png`, `device-lowend-compact-sci-170556-current.png`, `device-lowend-compact-basic-170613-current.png`
  - `galaxy_s22_ultra_user` latest: `device-galaxy-s22-ultra-user-basic-171038-current.png`, `device-galaxy-s22-ultra-user-sci-171057-current.png`, `device-galaxy-s22-ultra-user-sci-171117-current.png`, `device-galaxy-s22-ultra-user-basic-171136-current.png`
  - 최신 숫자 게이트: lowend basic/sci portrait/landscape PASS, S22 current basic/sci portrait/landscape PASS. `android-device-matrix-analysis.md` 전체 총평은 같은 날짜 폴더의 예전 실패 행까지 합산되어 FAIL로 보일 수 있으므로 latest timestamp 행을 기준으로 본다.
  - baseline pixel compare: S22 locked baseline `main-basic-portrait.png` vs 최신 S22 current `device-galaxy-s22-ultra-user-basic-171038-current.png`는 `diffPercent=87.057946`로 pixel identical이 아니다. 실기기 baseline/에뮬레이터 current, 언어/상태바/히스토리 차이가 섞여 layout-only 비교가 아니다.
- 실기기 baseline refresh:
  - 갱신 대상: `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`
  - 최신 갱신 파일: PNG 18장, XML 7개, README 1개.
  - 최신 백업: `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-170006/`
  - 최신 보고서: `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-refresh-report.md`
  - baseline 갱신 당시 APK SHA-256: `26E0969B4361617237350FA50115178AFD952AF2EBC76DE2636A80E53656CEDC`
  - 주의: 사용자 재확인 결과 세로 레이아웃이 깨져 보이는 상태로 baseline이 갱신되었으므로, 이 갱신분은 최종 승인 baseline으로 취급하면 안 된다. 수정 후 원본 백업(`...before-refresh-170006/`) 기준으로 복원/재갱신 필요.
- 최신 전체 모델 matrix:
  - 명령: `pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -IncludeBaseline`
  - 결과: 35.3분, OK 9, failed 0, overall PASS.
  - 최신 자동 리포트: `docs/quality/ui-evidence/2026-05-26/android-device-matrix-report.md`
  - 최신 숫자 분석: `docs/quality/ui-evidence/2026-05-26/android-device-matrix-analysis.md`
  - 수동 요약 보고: `docs/quality/ui-evidence/2026-05-26/all-model-scale-verification-1845.md`
  - 대표 최신 파일: `device-lowend-compact-basic-181240-current.png`, `device-galaxy-s22-ultra-user-basic-182451-current.png`, `device-zfold7-inner-split-basic-184023-current.png`, `device-tab-s9-tablet-sci-184423-current.png`.
- 최종 매트릭스 subset 산출물: [docs/quality/ui-evidence/2026-05-26/](../quality/ui-evidence/2026-05-26/)
  - `device-zfold7-inner-split-basic-142135-current.png`
  - `device-zfold7-inner-split-sci-142150-current.png`
  - `device-tab-s9-tablet-basic-142453-current.png`
  - `device-tab-s9-tablet-sci-142508-current.png`
  - `device-tab-s9-tablet-sci-142525-current.png`
  - `device-tab-s9-tablet-basic-142540-current.png`
  - `android-device-matrix-report.md` 생성 2026-05-26T14:25:53, subset 7.2분, 실패 모델 0.
  - 최신 숫자 게이트: `zfold7_inner_split` basic/sci portrait PASS, landscape UNSUPPORTED; `tab_s9_tablet` basic/sci portrait/landscape PASS. `android-device-matrix-analysis.md`의 `overall=FAIL`은 같은 날짜 폴더에 남아 있는 이전 일반폰 landscape 실패 행까지 합산된 결과다.

## 백로그 (다음에 할 수 있는 일)

각 항목 끝의 `[필요: ...]`는 폰/에뮬레이터/외부 인프라 의존성.

### ★0순위(신규). zfold7_inner_split 펼친 내부화면 레이아웃 붕괴
- 트리거: "Fold inner 깨짐", "펼친 화면 레이아웃", "300% 편차", "near-square 큰 화면"
- 증상: 2026-05-31 매트릭스에서 `zfold7_inner_split` 세로가 비례 편차 **300%+**(rowGapOverKeyHeight 315~341%, columnGap 47%, keyHeight 49~52%, lcdHeight 108.9%, miniHistory/resultTop 54%)로 전 캡처 중 가장 심각. 키가 198×33dp처럼 납작/와이드로 찌그러짐 — 펼친 정사각형에 가까운 큰 내부 화면에서 비례 정책 자체가 무너짐. landscape는 정책상 미지원이라 영향 범위는 inner 세로 2캡처.
- 추정 위치: `MainViewModel.SetViewportSize`의 near-square 큰 화면 ratio 분기 + LCD/키 높이 비율 계산이 이 폼팩터에서 baseline 비율을 못 따름. 이전(05-26) split 패널 제거는 됐으나 단일 계산기 비례가 안 맞는 단계.
- 스코프: 큼, 회귀 위험(다른 큰 화면 Tab/Fold-outer와 얽힘). [필요: 매트릭스 재검증]

### ★1순위. columnGapOverKeyWidth / rowGapOverKeyHeight 비율 드리프트 (세로·가로 다수 FAIL)
- 트리거: "columnGap 잡아", "가로 열 간격 맞춰", "rowGap 고쳐", "1순위 잔존"
- 증상: 버튼 열/행 간격↔키 크기 비율이 baseline과 어긋남. 2026-05-31 재확인: **가로뿐 아니라 세로에서도 다수 FAIL** — tab_s9 portrait 25.7%, lowend 17.85%, zfold-outer 13%, budget/flagship/samsung 세로, 다수 가로. **기준기기 S22 가로도 FAIL** → AVD 노이즈 아니라 공식 자체 문제. FAIL 34건 중 비율 드리프트가 최다 클러스터.
- 추정 위치: 가로 `ColumnSpacing = LandscapeKeypadColumnGapDp(8.0) × ScaleX`인데 star-grid 키 폭 분배로 비율이 안 맞음. `MainViewModel.LandscapeKeypadColumnGap` + 키 폭 계산 점검 필요.
- 스코프: 큼(가로 키패드 구조), 회귀 위험. [필요: 매트릭스 재검증]

### ★2순위. classic_16x9 짧은 LCD 결과 텍스트 클리핑 (`lcd`=FAIL pad0)
- 트리거: "classic_16x9 클리핑", "16:9 LCD 잘림", "짧은 LCD 결과 패딩"
- 증상: 16:9(ScaleY 최소)에서 결과 칸이 좁아 결과 텍스트가 LCD 가장자리에 0dp로 붙음. floor 수정은 세로 긴 compact는 잡았으나 짧은 LCD는 미해결. 실제 시각 결함.
- 수정 방향(미정): 짧은 LCD에서 결과 영역 하단 여백 확보 또는 결과 폰트를 LCD 높이에 더 강하게 종속. [필요: 매트릭스/시각 확인]

### A-새0. 비율 정규화 시각 비교 워크플로 표준화 — 완료(2026-05-29)
- 배경: 2026-05-29 사용자가 `Extract-CalcUpscalePair.ps1` 한 케이스(lowend basic portrait)로 시각 비교한 결과, baseline 대비 LCD 창이 큼을 즉시 확인했다(`lcdHeightRatio` 18.58% 메트릭 게이트와 일치).
- **Step 1 — AVD 한국어 통일**: `Capture-AndroidDeviceMatrix.ps1`이 APK install 직후 `cmd locale set-app-locales --user current com.seongji.retroscicalc --locales ko-KR`를 자동 호출. SSOT: 9.8.0절.
- **Step 2 — Extract-CalcUpscalePair 자동화**: `Analyze-AndroidDeviceMatrix.ps1`에 `-BaselineRatiosPath` 주면 분석 끝에 `Extract-CalcUpscalePair.ps1`을 자동 호출해 `upscale-pairs/` 폴더에 PNG 68장(baseline 4 + 슬러그×슬롯 32×2) 생성.
- **Step 3 — 시각 비교 룰 SSOT/스킬**: `docs/agents/emulator-loop.md` 9.8.2절 추가. `android-ui-visual-qa` 스킬(.claude/.codex)에 upscale-pairs 비교 절차 추가.
- 검증 필요: 다음 전체 매트릭스 캡처 시 (1) 한국어 라벨로 캡처되는지, (2) upscale-pairs가 자동 생성되는지 두 가지 확인.

### A-새0.1. 다음 매트릭스 한 번 돌려서 워크플로 end-to-end 검증
- 트리거: "전체 매트릭스 돌려서 한글 + upscale-pairs 확인", "한 번 더 전체"
- 스코프: 40~50분 (매트릭스 + 분석).
- 명령: `pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -IncludeBaseline` → `pwsh -NoProfile -File .\scripts\agent-loop\Analyze-AndroidDeviceMatrix.ps1 -EvidenceDir docs\quality\ui-evidence\<오늘> -BaselineRatiosPath docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json`
- 확인 사항: capture PNG에 한국어 라벨(`기록`/`메모`/`설정`), `upscale-pairs/` 자동 생성, 비율 편차 verdict.
- [필요: AVD 매트릭스 전체]

### A-새. baseline 비율 편차 잔여 메트릭 (lcdHeight/columnGap/SCI 끝남, 2개 남음)
- 트리거: "rowGap 고쳐", "keyWidth 큰 화면 정책"
- 스코프: 큼 (회귀 위험).
- 잔여 메트릭:

  | 메트릭 | FAIL (예상) | 코드 위치 |
  |---|---|---|
  | rowGapOverKeyHeight | 19건 | `MainPage.xaml`의 KeypadGrid/LandscapeKeypadGrid `RowDefinitions`에 박힌 fixed gap row(`*,4,*,4,*`). XAML binding 못 함 → `MainPage.xaml.cs` `ApplyCalculatorContentRows` 패턴 확장으로 RowDefinitions 동적 생성 필요. 큰 변경. |
  | keyWidthRatio | 9건 | 큰 화면(Tab/Zfold) 위주. 4-column grid가 화면 폭 전체를 4분할해 key 폭이 baseline 비율 0.225를 초과. 사용자 결정: "큰 화면도 비율 일치 코드 수정" → 좌우 padding 또는 column 폭 cap 필요. 정책 디테일 결정 필요. |

- 우선순위: `rowGapOverKeyHeight`가 영향 큼(19건). 단 코드 변경이 RowDefinitions 동적 생성이라 회귀 위험 큼 → 별도 세션 권장.

### A-새-검증. 최종 매트릭스 검증 — 완료(2026-05-29)
- 결과 (`docs/quality/ui-evidence/2026-05-29/android-device-matrix-analysis.{json,md}`):
  - ✅ SCI 토글: 모든 sci 캡처 sci_key≥3 (1차에서 이미 확인, 2차도 유지)
  - ✅ lcdHeightRatio max 편차 18.9% → 10.1% (절반 감소, Math.Max 제거 효과)
  - ✅ keyHeightRatio FAIL 9 → 6, WARN 12 → 23 (FAIL이 WARN으로 다운그레이드, lcdHeight 줄어서 buttonRowHeight 증가)
  - ✅ columnGapOverKeyWidth FAIL 28 → 22 (부분 개선, 큰 화면이 잔여)
  - ⚠️ rowGapOverKeyHeight FAIL 16 → 26 회귀 — PortraitGap 4.0→3.8 변경이 buttonRowHeight 증가로 이어졌고 KeypadGrid 내부 fixed 4dp rowGap이 그대로라 비율이 베이스라인보다 더 작아짐. **즉 잔여 백로그(KeypadGrid RowDefinitions 동적 생성)가 더 시급해짐**.
- 전체 28 FAIL, 4 WARN, 8 UNSUPPORTED (지원 32건 중 0 PASS, 4 WARN, 28 FAIL).

### A-새. baseline 비율 편차 28건 메트릭별 수정 (lcdToFirst 제거 후 갱신)
- 트리거: "비율 편차 고쳐", "ratio FAIL 잡아", "columnGap 맞춰", "lcdHeight 맞춰"
- 스코프: 큼. 메트릭별 코드 경로 + 매트릭스 재검증 1회/메트릭.
- 최신 통계 (2026-05-29 매트릭스 + 새 baseline-ratios, `docs/quality/ui-evidence/2026-05-29/android-device-matrix-analysis.{json,md}`):

  | 메트릭 | FAIL | WARN | max | 추정 위치 |
  |---|---|---|---|---|
  | columnGapOverKeyWidth | 26 | 2 | 66.0% | `MainPage.xaml` KeypadGrid `ColumnSpacing="4"`/landscape `8`/`6` 고정값. `MainViewModel`에 `ScaledColumnGap` 추가 + 바인딩 필요 |
  | rowGapOverKeyHeight | 19 | 6 | 67.8% | `KeypadGrid.RowSpacing`/landscape grid RowSpacing 고정값. 같은 패턴 |
  | keyHeightRatio | 18 | 8 | 36.1% | 키 높이가 baseline 0.082 비율 못 맞춤. portrait row 높이 계산(`MainPage.xaml.cs`) 검토 |
  | lcdHeightRatio | 14 | 10 | 18.9% | LCD가 프레임 대비 0.269 비율을 넘김. `DisplayPanel.HeightRequest` 또는 `LcdHeightRatio` 바인딩 |
  | keyWidthRatio | 9 | 4 | 34.1% | 큰 화면(Tab/Zfold) 위주. 큰 화면 column-span 정책 검토 |
  | lcdWidthRatio | 0 | 4 | 3.9% | 모두 WARN 이내, 우선순위 낮음 |

- 가장 효율적인 단일 수정 1순위: **`columnGapOverKeyWidth`** — 26건 한 번에 해결. portrait/landscape Keypad의 ColumnSpacing을 baseline 3.8dp × `ScaleX` 바인딩으로 변경.
- 큰 화면 정책: 사용자 결정(2026-05-29) — 큰 화면(Tab S9, Zfold)도 비율 일치하도록 코드 수정. 즉 슬러그별 임계값 완화 안 함.
- [필요: 매트릭스 메트릭별 재검증]

### A-새-bug. SCI 토글 실패 조사
- 트리거: "sci 토글 안 됨", "sci key 2개", "sciVisible FAIL"
- 스코프: 디버깅 + 매트릭스 한 번.
- 2026-05-29 매트릭스에서 모든 슬러그 sci 모드 캡처가 `sci key count = 2`로 FAIL(과학 키 sin/cos/tan/log/ln 등이 안 보임). 한국어 라벨 도입과 동시에 발생했으나 토글 버튼 텍스트는 `SCI` 유지라 라벨 변경이 직접 원인은 아닐 수 있음. uidump 확인 결과 sci 모드 캡처의 `Key_*` resource-id에 sci 키들이 없음 — 캡처 시점에 SCI 토글이 안 됐다는 뜻. landscape에서 "WARNING: SCI toggle button not found in landscape" 로그도 나옴. 매트릭스의 SCI 토글 절차(`Capture-AndroidDeviceMatrix.ps1` 캡처 단계) 검토 필요.
- [필요: 매트릭스 한 번]

### A. 이번 전체 매트릭스 수정분 커밋
- 트리거: "커밋해", "현재 상태 저장", "최종 검증분 커밋"
- 스코프: 5~10분.
- 이번 세션의 A/C gap 룰 문서, analyzer, landscape layout, matrix stale-capture fix, tests/report/memory 변경을 선별 stage 후 커밋한다. 2026-05-28 최신 evidence(`android-device-matrix-analysis.md`, `android-device-matrix-report.md`, `android-device-matrix-runlog.json`, 관련 PNG/meta/uidump`)를 포함할지 사용자 의도에 맞춰 확인한다. untracked evidence 대량 파일과 `.claude/*`는 요청 없으면 제외한다.
- [필요: git만]

### A-최신. 2026-05-29 current-code evidence 커밋 여부 결정
- 트리거: "evidence도 커밋해", "5/29 캡처 포함해서 저장", "현재 캡처 기준으로 남겨"
- 스코프: 5분.
- 현재 커밋 `4539975`와 동일한 코드로 만든 `docs/quality/ui-evidence/2026-05-29/` 산출물을 커밋에 포함할지 결정한다. 사용자가 단순 확인만 원하면 evidence는 untracked로 둘 수 있고, baseline 갱신을 원하면 별도 기준 갱신 플로우로 진행한다.
- [필요: git만]

### B. 전체 매트릭스 재검증 반복
- 트리거: "한 번 더 전체", "최종 전 재검증", "다시 전체 PASS 확인"
- 스코프: 30~40분.
- 이미 2026-05-28 11:49 전체 PASS가 있다. C#/XAML을 더 고치면 먼저 Debug x64 APK를 명시 재빌드하고 SHA-256을 확인한 뒤 `Capture-AndroidDeviceMatrix.ps1 -IncludeBaseline`을 다시 실행한다.
- [필요: AVD 매트릭스 전체]

### A0. 수정 후 실기기 baseline 재갱신
- 트리거: "baseline 다시", "최종 baseline 갱신", "폰 캡처로 기준 바꿔"
- 스코프: 중간.
- 현재 오염된 2026-05-27 baseline은 회전 복귀 guard 수정 전 APK로 갱신된 파일이다. 사용자 승인 후 최신 APK(`88840C57...`) 기준으로 다시 캡처해 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`를 덮어쓴다. 필요하면 `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-170006/` 백업에서 원본 복원 후 재갱신한다.
- [필요: 갤럭시 실기기]

### B. push + PR 생성
- 트리거: "push", "PR 올려", "리뷰 받자"
- 스코프: 5분.
- 세 커밋(`bef5541`, `8d30b18`, `89df348`)을 origin에 push 후 PR description에 메모리 흡수 의도 + baseline 갱신 + 4슬롯 S22 비교 + 8 AVD 매트릭스 회귀 검증 요약을 담는다.
- [필요: github 접근만]

### C. ThemeService 테스트 3건 정리
- 트리거: "테스트 다 그린으로", "ThemeServiceStartupTests 고쳐"
- 스코프: 별도 조사 필요.
- 전체 `dotnet test`에서 남은 실패 3건은 이번 Android scale 작업과 직접 관련 없는 `ScientificCalculator.Mobile.Tests.Services.ThemeServiceStartupTests`다. `ThemeService.Android.cs` 존재 기대와 `ApplyPlatformSystemBars(CurrentTheme)`, `EnsureThemeApplied(theme, forceReplace: true)` 호출 기대가 현재 코드와 맞지 않는다.
- [필요: 코드 분석만, 폰 불필요]

### D. ce-compound 학습 캡처
- 트리거: "학습 정리", "compound", "이번 교훈 남겨"
- 스코프: 10~20분.
- 이번에 발견한 함정("`Grid.RowDefinitions` 문자열 바인딩은 테스트/빌드를 통과해도 Android 런타임에서 실제 레이아웃을 깨뜨릴 수 있음", "VSM `RowDefinition.Height`에 `Auto`/`*`를 넣으면 XamlC가 막을 수 있음")을 [docs/solutions/](../solutions/)에 영구 학습으로 저장. `docs/agents/project-memory.md`에는 짧은 메모리를 이미 추가했다.
- [필요: 코드 분석만]

### E. pre-existing 무관 실패 3건 정리
- 트리거: "테스트 다 그린으로", "ThemeServiceStartupTests 고쳐"
- 스코프: 별도 조사 필요 (어디부터 깨졌는지 git log로 추적).
- `ScientificCalculator.Mobile.Tests.Services.ThemeServiceStartupTests` 3건. 이번 작업과 무관하지만 CI 신뢰성을 위해 정리. 우선순위 낮음.
- [필요: 코드 분석만]

## 컨텍스트 / 유의 사항

- C#/XAML 수정 후 matrix를 돌릴 때 기존 APK가 재사용될 수 있다. 반드시 Debug x64 APK를 명시 빌드하고 `Get-FileHash`로 SHA-256을 확인한 뒤 캡처한다.
- matrix 내부에서 `Deploy-AndCapture.ps1`를 호출할 때는 반드시 `-DeviceSerial $serial`을 넘긴다. 다중 emulator가 잠시 남는 Fold/Tablet 구간에서 이 인자가 빠지면 캡처가 실패하고 같은 날짜 폴더의 오래된 PNG를 주워 stale FAIL/WARN을 만들 수 있다.
- A/C gap 판정은 LCD 안쪽 유리/텍스트가 아니라 LCD 외곽 패널 기준, 버튼 shadow가 아니라 버튼 본체 기준이다. 최신 analyzer의 `A/C gap` 컬럼이 `WARN`/`FAIL`이면 PNG 눈대중으로 PASS라고 보고하지 않는다.
- 최신 2026-05-28 전체 matrix는 S22 locked baseline을 덮어쓰지 않았다. 전체 사이즈 검증을 위한 현재 코드 비교 캡처만 evidence 폴더에 생성했다.
- portrait row 계산은 `CalculatorContent.Height`가 아니라 `CalculatorContentHost.Height` 같은 부모 host 가용 높이를 기준으로 해야 한다. 20dp 미만 키 높이는 비례 문제가 아니라 레이아웃 붕괴로 본다.
- "메모리 행을 별도 사이즈로 관리하지 않는다"는 정책이 [docs/agents/emulator-loop.md](emulator-loop.md) 11장에 박혀 있다. 다음에 누가 `PortraitMemoryRowHeightDp` 같은 상수를 만들려고 하면 그 SSOT 라인이 막아준다. 단계 2.1 회귀의 원인 분석도 같은 라인에 있다.
- Fold inner 세로 캡처는 Android system bar를 뺀 앱 영역에서 `width > height`가 될 수 있다. 이 때문에 단순 `width > height`로 landscape를 켜면 portrait-only Fold inner가 landscape toolbar를 표시한다. 현재는 `MainViewModel.SetViewportSize`에서 큰 화면 near-square ratio를 portrait로 유지한다.
- Fold/Tablet에서 split 패널을 끄더라도 계산기 폭을 600/720dp로 묶으면 큰 화면 정책 위반이다. 현재는 panel column만 `0`으로 닫고 계산기 shell은 `Fill`로 둔다.
- S22 Ultra baseline PNG는 [docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/](../quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/)의 **기존 디렉터리를 덮어쓰는 방식**으로만 갱신한다. 새 datestamp 폴더를 만들지 않는다. 디렉터리명의 `2026-05-25`는 폴더 식별자일 뿐, 잠금 시점은 git log로 확인.
- baseline 비교 시 "동일/no-op/pixel identical" 주장은 [scripts/agent-loop/Compare-PngPair.ps1](../../scripts/agent-loop/Compare-PngPair.ps1)으로 숫자를 받아야 한다. 폰 상태바(시계/배터리)는 자연스럽게 다르므로 계산기 영역만 비교하려면 상하 시스템 바를 잘라낸 후 비교한다 (2026-05-26 세션에서 사용한 PowerShell `System.Drawing` crop 패턴 참고).

---

(updated: 2026-05-26, by Codex, commit pending — Fold/Tablet split 제거 및 subset 재캡처 PASS)
(updated: 2026-05-26, by Codex, commit pending — portrait toolbar S22 ScaleY 적용 및 lowend/S22 subset 재캡처 PASS)
(updated: 2026-05-26, by Codex, commit pending — lowend compact AVD 창모드 실행 및 최신 APK 설치/런치 완료)
(updated: 2026-05-26, by Codex, commit pending — 갤럭시 S22 Ultra 실기기 최신 Debug ARM64 설치/실행 완료)
(updated: 2026-05-26, by Codex, commit pending — 실기기 Galaxy S22 Ultra baseline PNG 18장/XML 7개 갱신 및 비교 보고서 작성)
(updated: 2026-05-26, by Codex, commit ff86d14 — 전체 모델 matrix 재검증 PASS 및 수동 요약 보고서 작성)
(updated: 2026-05-27, by Codex, commit pending — landscape Display/toolbar S22 ScaleY 적용 및 S22-like emulator Debug 설치/실행 완료)
(updated: 2026-05-27, by Codex, commit pending — Basic landscape 5행 unified grid로 `=` 제외 버튼 동일 높이 구조 적용 및 S22-like emulator 재설치/캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — landscape 버튼 스타일 5종에 `VerticalOptions=Fill` 추가, XAML 테스트 57개 통과, emulator-5554 Debug 재설치 및 `landscape-button-fill-fix-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — landscape LCD 상단 시각 여백 보정용 `LandscapeDisplayTopInsetDp=8` 추가, emulator-5554 Debug 재설치 및 `landscape-panel-gap-fix-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — 사용자 피드백에 따라 LCD 이동 보정 제거, 버튼 `VerticalOptions=Fill`만 유지, 테스트 57개 통과, emulator-5554 Debug 재설치 및 `landscape-button-height-gap-fix-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — Basic landscape를 `C=6` 명시 gap row + 하단 외곽 margin 구조로 변경, 테스트 57개 통과, emulator-5554 Debug 재설치 및 `landscape-explicit-gap-rows-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — `landscape-bottom-gap-check-*` 캡처로 확인: row 구조상 하단 A를 뒀지만 실제 MAUI Button 본체 하단은 프레임 하단 gap 위치까지 내려오지 않고 shadow/빈 영역이 남음)
(updated: 2026-05-27, by Codex, commit pending — 임시 DEBUG bounds 로그로 원인 재확정: `Key_0_BasicLandscape` native bottom=955와 `LandscapeBasicKeypadGrid` bottom=955로 버튼은 row 하단까지 채움. 큰 하단 gap은 Button 렌더 문제가 아니라 grid bottom margin + 내부 패널 padding을 중복 적용한 구조 문제)
(updated: 2026-05-27, by Codex, commit pending — 중복 bottom margin 제거 및 임시 DEBUG bounds 로그 제거, 테스트 57개 통과, emulator-5554 Debug 재설치 및 `landscape-bottom-margin-removed-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — 사용자 기준을 shadow 제외 버튼 본체로 확정. Basic landscape grid bottom margin을 `0,0,0,-6`으로 보정해 버튼 shadow는 프레임 쪽으로 자연 침범 허용, 테스트 57개 통과, emulator-5554 Debug 재설치 및 `shadow-excluded-bottom-gap-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — 코드 기준 A/LCD/C/row gap 규칙 점검: Basic landscape에는 명시 gap row로 적용되어 있으나 portrait와 scientific landscape는 별도 row 구조라 전 방향/전 모드 공통 적용 상태는 아님)
(updated: 2026-05-27, by Codex, commit pending — 사용자에게 전 방향/전 모드 A/C 공통 row 모델 재구성 플랜 제시 예정: 핵심 리스크는 portrait/scientific 키 높이 변화, `=` span, scientific mode 2단 패널, 기존 S22 baseline과 전 모델 matrix 회귀)
(updated: 2026-05-27, by Codex, commit pending — 전 방향/전 모드 explicit gap row 재구성 진행: portrait `CalculatorContent`/`KeypadGrid`/`PortraitScientificPanel`, landscape scientific grid를 명시 C row 구조로 변경. 초기 캡처에서 `Margin=0,0,0,-6`가 0행 본체를 잘라 `Margin=0`으로 보정. 테스트 57개 PASS, emulator-5554 Debug Embedded 재설치/실행 및 `unified-gap-row-layout-fixed-*` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — 사용자 요청으로 세로 Basic/SCI 재캡처. 첫 SCI 캡처에서 scientific 패널이 MR 행 뒤에 겹치는 FAIL 발견. 원인: `ApplyCalculatorContentRows()`가 size 변경 때만 실행되어 SCI 토글 후 `CalculatorScientificRow`가 stale height로 남음. `OnViewModelPropertyChanged`에서 portrait/scientific/landscape 관련 파생 속성 변경 시 row 재계산하도록 수정. 테스트 57개 PASS, emulator-5554 재설치 후 `portrait-basic-gap-review-fixed-131708-current.png`, `portrait-sci-gap-review-fixed-131710-current.png` 캡처 완료)
(updated: 2026-05-27, by Codex, commit pending — 세로 A/C 룰 코드 점검: portrait는 `CalculatorDisplayGapRow=4`, `CalculatorToolbarGapRow=4`, SCI 모드에서 `CalculatorScientificGapRow=4`, `PortraitScientificPanel RowDefinitions=44,4,44`, `KeypadGrid RowDefinitions=*,4,...,4,*`로 모든 세로 버튼/패널 사이 C=4 명시. A는 외곽/내곽 Border padding(`8` + `10`)으로 상하 대칭이며 grid row로 따로 존재하지 않음)
(updated: 2026-05-27, by Codex, commit pending — 사용자 용어 정정 반영: `LCD` 하단↔`SCI`/toolbar 행 상단 간격도 `C`다. `A`는 프레임 상단↔LCD, 마지막 버튼 본체↔프레임 하단에만 해당. shadow 제외 기준 유지)
(updated: 2026-05-27, by Codex, commit pending — 세로 SCI 버튼 행 높이 코드 점검: `ToolbarPanel`은 `PortraitToolbarHeight=48*ScaleY`, `PortraitScientificPanel`은 `44,4,44`, `KeypadGrid` 버튼 행은 `*` 균등 분배라 keypad 내부끼리는 같지만 toolbar/scientific/keypad 전체 버튼 행 높이는 서로 같지 않음. C gap은 4로 동일)
(updated: 2026-05-27, by Codex, commit pending — 사용자 새 기준 확정: 세로/가로, Basic/SCI 모두 버튼 행 높이는 모드 안에서 동일해야 한다. `=`처럼 명시 row span하는 버튼만 예외. 모든 버튼 행 사이 간격은 동일한 C. 현재 세로 코드는 이 기준 미충족이므로 다음 수정 대상)
(updated: 2026-05-27, by Codex, commit pending — 세로/가로 Basic/SCI 동일 버튼행 기준 적용 후속: 잔여 `CalculatorContent RowSpacing=4` 제거, `PortraitFrameSafetyInsetDp=0` 보정, 테스트 57/57 PASS, emulator-5554 Debug 재설치/실행 및 `portrait-equal-rows-*-frame-inset0-*` 캡처 완료. 에뮬레이터는 Basic 화면으로 되돌려 둠)
(updated: 2026-05-27, by Codex, commit pending — 사용자 요청으로 landscape Basic/SCI 캡처 재확인. `landscape-gap-row-basic-check-151812-current.png`, `landscape-gap-row-sci-check-151814-current.png` 저장. 캡처상 같은 모드 내 버튼 본체 높이는 `=` span 예외 외 균등해 보이며, 에뮬레이터는 landscape Basic 상태로 둠)
(updated: 2026-05-27, by Codex, commit pending — landscape LCD↔첫 버튼 gap 정정: shadow 제외 LCD 본체 하단 기준으로 약 34px라 버튼 행 사이 C 약 19~20px와 다름. 코드 원인은 `MainPage.xaml.cs` landscape branch의 `CalculatorDisplayGapRow = *` 가변 spacer)
(updated: 2026-05-27, by Codex, commit pending — landscape grid margin을 `0,-4,0,0`로 보정해 LCD 본체↔첫 버튼 본체 gap을 C 수준으로 조정. XAML snapshot 갱신, 테스트 57/57 PASS, S22 user-profile matrix subset Overall PASS 및 4상태 캡처 저장)
(updated: 2026-05-27, by Codex, commit pending — 사용자 요청으로 `DeviceMatrix_galaxy_s22_ultra_user` visible emulator를 다시 띄우고 기존 최신 Debug x64 APK를 `-SkipBuild`로 설치/실행 완료. emulator-5554, install 16.7s, launch 10.4s)
(updated: 2026-05-27, by Codex, commit pending — 현재 코드 Debug ARM64 APK를 갤럭시 실기기 `R5CT21P7QQA`에 설치/실행하고 locked S22 baseline PNG 18장/XML 7개를 실기기 캡처로 갱신. 수신전화 오염 캡처는 폐기 후 재캡처)
(updated: 2026-05-27, by Codex, commit pending — 실기기 세로 파손 재확인: `SCI` toolbar 행이 126px→166px으로 커진 것이 직접 원인. 현재 갱신 baseline은 최종 승인 기준으로 쓰면 안 됨)
(updated: 2026-05-27, by Codex, commit pending — 실기기 회전 회귀 캡처 저장: `galaxy-portrait-after-landscape-regression-190822-current.png`. 가로→세로 복귀 후 버튼 row가 얇게 찌그러지고 하단이 크게 비는 중대 버그)
(updated: 2026-05-27, by Codex, commit pending — 회전 복귀 찌그러짐 수정: portrait content height guard + delayed retry 추가, 테스트 57/57 PASS, 갤럭시 최신 APK 설치 및 `galaxy-fix-after-forced-portrait-return-191604-current.png`에서 찌그러짐 해소 확인)
(updated: 2026-05-27, by Codex, commit pending — 전체 모델 matrix 정밀 재검증 중 초기 portrait Basic 버튼 붕괴를 발견/수정. Debug x64 APK 명시 재빌드 후 전체 matrix 32/32 지원 캡처 PASS, 최종 리포트 `all-model-final-verification-2241.md` 작성)
(updated: 2026-05-28, by Codex, commit pending — `docs/quality/ui-evidence/2026-05-27/`에서 마지막 전체 매트릭스 캡처 세트만 남기고 이전 중간 캡처/분석/백업 디렉터리 삭제. 남은 파일 101개, 하위 디렉터리 0개)
(updated: 2026-05-28, by Codex, commit pending — lowend landscape 두 PNG 분석: 자동 PASS이나 모든 요소가 S22 baseline X/Y PNG scale로 적용된 것은 아님. LCD/button/border/gap 중 일부는 fixed dp/star grid이며 LCD border thickness도 현재 `min(scaleX, scaleY)` 적용이 아님)
(updated: 2026-05-28, by Codex, commit pending — 사용자 확정에 따라 Android scale 룰 변경: 계산기 외곽/LCD/버튼 테두리와 divider 선 굵기는 고정값이 아니라 `scaleUniform = min(scaleX, scaleY)` 등방 스케일 필수. `AGENTS.md`/`CLAUDE.md`/SSOT/양쪽 스킬 갱신 완료)
(updated: 2026-05-28, by Codex, commit pending — 사용자 정정에 따라 Android font scale 룰 변경: LCD/버튼/toolbar 컨트롤 크기에 비례해 폰트 크기도 증감해야 함. glyph 가로 찌그러짐은 금지, width clamp는 clipping 방지 예외)
(updated: 2026-05-29, by Codex, commit 4539975 — 현재 커밋 코드로 Debug x64 APK 재빌드 및 `docs/quality/ui-evidence/2026-05-29/` 전체 matrix 재생성. 지원 캡처 32개 PASS, 정책상 미지원 8개, PNG 최종 32장만 유지)
(updated: 2026-05-31, by Codex, commit pending — 계산기 UI 용어 SSOT `docs/agents/ui-layout-terminology.md` 생성 및 AGENTS/CLAUDE/emulator-loop/Codex·Claude visual QA 스킬/project-memory 링크 반영)
(updated: 2026-05-31, by Codex, commit pending — `adb -e` 금지 및 explicit serial/`-DeviceSerial` 필수 룰을 SSOT, AGENTS/CLAUDE, Codex/Claude Android 스킬, project-memory에 반영)
(updated: 2026-05-28, by Codex, commit pending — scale/font/border 구현 후 Debug x64 APK 명시 빌드, 전체 Android device matrix 재캡처 완료. `2026-05-28T11:49` 자동 분석 기준 지원 캡처 32개 PASS, 정책상 미지원 8개, WARN/FAIL/누락 0)
(updated: 2026-05-28, by Codex, commit pending — A/C gap 강제 룰 문서/스킬/자동 게이트 추가, landscape gap 구조 수정, stale capture 방지 `-DeviceSerial` 및 AVD 이름 기반 serial 선택 패치, final 전체 matrix `2026-05-28T18:07` Overall PASS)
(updated: 2026-05-28, by Codex, commit pending — 사용자 요청으로 `docs/quality/ui-evidence/2026-05-28/`의 PNG를 final runlog 기준 최신 32장만 남기고 이전 PNG 266장 삭제. meta/json/xml/report는 유지)
(updated: 2026-05-28, by Codex, commit pending — 사용자 지적으로 `device-zfold7-inner-split-basic-180125-current.png`의 Fold inner 버튼 라벨 clipping을 발견. 이전 matrix `Overall: PASS` 최종 승인 보고는 철회해야 하며, 스킬/SSOT/메모리에 "Overall PASS는 최종 승인 아님, 원본 PNG high-risk visual inspection 및 button label clipping FAIL" 룰 추가)
(updated: 2026-05-28, by Codex, commit pending — 사용자 요청으로 Android evidence PNG 정리 룰 추가: 최종 보고 전 최신 `android-device-matrix-runlog.json`이 참조하는 PNG만 남기고 같은 날짜 중간 PNG는 삭제. meta/json/xml/report는 기본 보존)
(updated: 2026-05-28, by Codex, commit pending — Fold inner 버튼 라벨 clipping 수정: portrait 실제 button row height를 ViewModel에 전달하고 portrait 버튼/toolbar/scientific 폰트를 row height × 0.62로 clamp. targeted tests 87/87 PASS, Debug x64 build PASS, `zfold7_inner_split` subset 재캡처 PASS. 새 PNG `device-zfold7-inner-split-basic-195853-current.png`, `device-zfold7-inner-split-sci-195909-current.png` 원본 눈검사에서 라벨 잘림 해소 확인)
(updated: 2026-05-29, by Codex, commit 5e746cd — 모델 호환성 베타 마감: Fold inner 라벨 clipping 수정, stroke/font/radius/shadow strict scale 룰 구현/문서화, targeted tests 88/88 PASS, evidence PNG 최신 32장 유지)
(updated: 2026-05-30, by Codex, commit 7cd9b17 — `docs/quality/ui-evidence/2026-05-29/` 중간 PNG 96장 삭제, 최신 runlog 참조 PNG 32장만 유지)
(updated: 2026-05-31, by Codex, commit pending — UI 용어 표시 PNG 2장 생성 후 사용자 지적으로 `LCD outer frame` 3번 bounds를 검은 베젤 포함 전체 LCD 외곽으로 수정하고, 2번은 `Frame band` 기준 표시로 조정. PNG 범례는 해설 문장 없이 `영역 용어` 01~14 전체 + `간격 용어` 15~22 전체를 `번호 용어(한글 별칭)` 형식으로 표시. Codex UI에서 PNG `열기` 버튼이 반응하지 않아 `ui-layout-terminology.md`에 이미지 embed를 추가하고, 이미지 전용 wrapper `docs/agents/ui-layout-terminology-images.md`를 생성. `.gitignore`에 해당 문서용 PNG 추적 예외 추가)
(updated: 2026-05-31, by Claude, commit d894f9b — 2026-05-31 Codex의 미커밋 용어 SSOT/PNG + adb -e 금지 룰 + 관련 라우팅/스킬/메모리 동기화 14개 파일을 한 `docs:` 커밋으로 정리. 코드 변경 0·+192줄. 로컬 설정·evidence 산출물은 제외해 추적 트리 클린)
(updated: 2026-05-31, by Codex, commit pending — baseline 재설계 상담: A gap을 outer/inner shell 간격(8dp) 수준으로 줄여 LCD/버튼 크기에 돌리는 방향, landscape gap을 portrait 대비 과도하게 넓지 않게 재정의하는 방향, LCD stroke와 검은 bezel 시각 두께를 분리 검증해야 함을 기록)
(updated: 2026-05-31, by Codex, commit pending — baseline 재설계 코드 실험 진행: `S22UltraSizing`에서 `InnerShellPaddingDp 10→6`, `PortraitDisplayHeightDp 208→212`, `LandscapeDisplayHeightDp 120→124`, `LandscapeKeypadColumnGapDp 8→4`, `LandscapeKeypadRowGapDp 6→4`로 변경하고 `MainViewModel.LandscapeGap`을 전용 `LandscapeGapDp`로 분리했다. XAML hard-coded landscape keypad margin은 0으로 정리했고 `CalculatorContent.RowSpacing/ColumnSpacing`도 0 실험 중. 테스트 61개 통과, Debug x64 publish 후 S22 subset 캡처 완료. 판정: portrait basic은 PASS, portrait sci는 old baseline ratio 기준 rowGapOverKeyHeight FAIL이나 새 baseline 후보 의도 변경. landscape는 아직 baseline-ready 아님 — 최신 `device-galaxy-s22-ultra-user-basic-090311-current.png` 기준 analyzer가 `gaps=WARN`, `topAOverBottomA=189.37%FAIL`, `lcdHeightRatio=19.37%FAIL` 등을 냈다. 다음 작업은 landscape를 star row/VisualState 보정이 아니라 portrait처럼 contentHeight 기반 공식(`Top A + LCD + C + row/gap formula + Bottom A`)으로 재구성하는 것. 캡처 전 반드시 `dotnet publish ... android-x64 ...`를 먼저 실행해야 stale APK를 피한다.)
(updated: 2026-05-31, by Codex, commit pending — multi-emulator 자동 정리 룰/구현 강화: matrix 캡처는 preflight와 각 AVD boot 전 기존 emulator serial을 자동 종료하고, visible 단일 루프는 stale `DeviceMatrix_*`만 자동 종료한다. 일반 visible emulator 2대 이상은 임의 선택하지 않고 `-DeviceSerial` 필요.)
(updated: 2026-05-31, by Codex, commit pending — `LCD→첫 행` gap을 C에서 A 정책으로 변경. 세로 S22 Basic gap PASS, 세로 SCI는 gap PASS/ratio WARN, 가로 S22는 top/bottom A 불균형으로 FAIL 유지.)
