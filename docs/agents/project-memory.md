# 프로젝트 메모리

이 문서는 Codex/Claude가 로컬 파일로 공유하는 프로젝트 장기 메모리다. 새 세션이나 실질적인 작업을 시작할 때 관련 항목만 적용하고, 작업 중 발견한 오래 지속될 사실은 간결하게 갱신한다.

## 사용자 선호

- 리포트, 분석 문서, 자동 생성 `.md`/`.json` 요약, 시각 QA 보고서, 수정 계획, 캡처 분석, 출시 점검표는 사용자가 다른 언어를 명시하지 않는 한 한글로 작성한다.
- 설명은 실제 사용자에게 보이는 변화부터 말하고, 구현 세부 설명은 필요한 만큼만 붙인다.

## 프로젝트 운영 메모리

- 프로젝트 전용 규칙은 전역 지침보다 로컬 `AGENTS.md`, `CLAUDE.md`, `docs/agents/`, `.codex/skills/`, `.claude/skills/`에 둔다.
- 버전업/수익화/Pro 안내/결제 정책은 `docs/agents/versioning-policy.md`를 SSOT로 따른다. 현재 제품 방향은 1.0 무료 출시, 1.1 Pro 존재 알림, 1.2 실제 Pro/결제 도입이며, 기존 무료 사용자의 1.0 기능은 업데이트 후에도 잠그지 않는다. Free/Pro를 동시에 다뤄야 하면 먼저 `RetroSciCalcEdition=Free|Pro` 빌드 변형과 패키지명 분리를 확인한다. 권장 패키지는 Free `com.silverbell.retroscicalc`, Pro `com.silverbell.retroscicalc.pro`다.
- 사용자가 “무료버전 바로 전 Pro”를 요구하면 새 Pro를 임의로 만들지 말고 무료화 커밋 `cc557cf`의 직전 커밋 `92074bc`를 기준으로 기능을 복원한다. 해당 무료화 커밋은 Pro/환율/그래프/햅틱/소리를 제거했으므로, Pro 복원 검증에는 `VIBRATE` 권한, `settings.haptics.*`, `settings.sound.*`, `sound_digital.wav`/`sound_error.wav`, Pro 설정 패널을 함께 확인한다.
- Pro 실기기 설치를 완료했다고 보고하려면 패키지 `com.silverbell.retroscicalc.pro` 설치/launch 성공만으로 부족하다. Free `com.silverbell.retroscicalc`와 Pro가 동시에 있을 수 있으므로, 첫 화면 또는 설정 화면에서 사용자가 구분 가능한 Pro 표식(`PRO DEG` 등)과 Pro 전용 컨트롤 노출을 캡처로 확인한다.
- 히스토리 10개 CSV 내보내기는 1.0 무료 기능으로 유지한다. Pro 후보는 무료 CSV 내보내기를 잠그는 방식이 아니라 확장 백업, 대량 내보내기, 기기간 동기화처럼 추가 가치로 설계한다.
- Codex/Claude 공용 동작은 양쪽 파일과 양쪽 스킬을 함께 갱신해 행동을 맞춘다.
- 사용자가 "프로젝트 로컬 지침/스킬"이라고 하면 `AGENTS.md`, `CLAUDE.md`, `docs/agents/*.md`, `.codex/skills/`, `.claude/skills/`, `docs/agents/project-memory.md`, `docs/solutions/`, 라우팅 표 중 필요한 위치를 골라 Codex/Claude 동작을 맞추라는 뜻으로 해석한다.
- 전역 자동 메모리 캡처 원칙의 이 프로젝트 저장소는 이 문서, 로컬 `project-memory-loop` 스킬, `docs/solutions/`다.
- Codex/Claude의 지속 메모리 SSOT는 이 문서와 로컬 스킬이다.
- 메모리는 사용자가 명시적으로 "기억해"라고 말할 때만 쓰는 것이 아니다. 에이전트가 스스로 한 실수, 사용자가 바로잡은 표현/정책, 반복될 가능성이 있는 검증 누락을 발견하면 작업 마무리 전에 이 문서 또는 `docs/solutions/`에 남길지 판단한다.
- 인증된 웹 콘솔, 특히 HomeTax/정부/세무/금융 사이트에서는 메뉴 탐색을 넓은 텍스트 검색으로 처리하지 않는다. `설치`, `신청`, `조회`, `확인` 같은 흔한 단어는 엉뚱한 업무 메뉴와 충돌할 수 있으므로, 정확한 menu id/전체 라벨/주변 섹션이 맞을 때만 클릭한다.
- 인증 화면 자동화에서 필요한 목적 필드만 읽는다. 전체 DOM/input 덤프는 주민등록번호, 전화번호, 이메일, 주소 같은 민감정보를 노출할 수 있으므로 whitelist 방식으로 좁히고, 실수로 본 민감정보는 리포트/메모리에 남기지 않는다.
- 정정/신고/신청 폼은 기존 정보가 보여도 edit context다. 읽기 전용 조회/증명 화면을 먼저 찾고, 정정 폼을 열어야 하면 조회/펼치기/다음 화면 표시와 저장/제출/신청을 명확히 구분해 사용자에게 보고한다.
- Windows PowerShell에서 Node/CDP 자동화를 할 때 Bash식 heredoc(`node - <<'JS'`)을 쓰지 않는다. inline script는 PowerShell here-string `@' ... '@ | node -`을 사용하고, 후보 확인/클릭/검증을 별도 명령으로 나눠 PowerShell 문법 오류와 실제 사이트 동작 실패를 분리한다.

## 반복 회귀 / 보호 동작

- 반복 회귀나 보호 동작을 발견하면 이 문서 또는 `docs/solutions/`에 검증 방법과 함께 남긴다.
- Android 화면 크기/캡처/설치 관련 보호 동작은 기존 `docs/agents/emulator-loop.md`와 Android 로컬 스킬을 우선한다.
- Android UI 수정 루프는 먼저 `Verify-LayoutSpec.ps1` Tier 0로 계산값 drift를 잡고, 필요하면 `Measure-LayoutOracle.ps1`로 기하 후보를 더 좁힌 뒤 warm emulator 또는 matrix 캡처로 Android 픽셀을 확인한다. Layout Oracle v1 trusted 범위는 `representativeColumnGapDp`와 `representativeRowGapDp`뿐이며, `lcdToFirstRowGapDp`, A gap, LCD 가로바/결과 숫자/ink 위치는 advisory 또는 Android 캡처 필수다. Tier 0/Oracle PASS는 PNG 픽셀 증거가 아니며 최종 ColdMatrix를 대체하지 않는다.
- 단일 visible emulator 루프는 `-Target emulator`일 때 기본 AVD `CalcPreview_Pixel6Pro`를 자동 부팅/재사용할 수 있다. 여러 일반 emulator가 떠 있으면 여전히 임의 선택하지 않고 `-DeviceSerial`을 요구한다.
- 계산기 UI 디자인 용어는 `docs/agents/ui-layout-terminology.md`를 따른다. `테두리`, `LCD`, `간격`, `버튼`처럼 모호한 표현은 `Outer shell stroke`, `LCD outer frame`, `LCD stroke`, `Button body`, `A gap`, `C gap`, `Column gap` 등으로 구체화한 뒤 분석/수정한다.
- 사용자가 어떤 도구/에이전트 관련 항목을 "지우고 사용하지 않는다"고 정하면, "기본으로 쓰지 않음"처럼 약하게 남기지 말고 라우팅, 스킬 폴더, 템플릿, 보조 문구까지 검색해 제거한다.
- Fold inner 세로 캡처는 Android system bar를 뺀 앱 영역에서 `width > height`가 될 수 있다. Fold/Tablet 방향 판정은 단순 `width > height`가 아니라 near-square 큰 화면을 portrait로 남기는 ratio threshold를 둬야 하며, 검증은 `zfold7_inner_split` PNG에서 landscape toolbar가 뜨지 않는지 직접 확인한다.
- Fold/Tablet에서 split 패널을 금지한다는 말은 계산기를 폰 폭으로 letterbox하라는 뜻이 아니다. 큰 화면은 `LargeScreenHost`/`CalculatorShell`을 `Fill`로 두고, side panel column만 `0`으로 닫아 계산기 본체가 가용 폭을 써야 한다.
- MAUI `Grid.RowDefinitions`를 런타임 문자열 바인딩으로 바꾸는 방식은 빌드/일부 XAML 테스트를 통과해도 Android 실제 렌더링에서 LCD/키패드 배치가 크게 깨질 수 있다. `RowDefinition.Height`를 동적으로 바꿔야 하면 named `RowDefinition`을 두고 viewport 갱신 직후 code-behind에서 `GridLength`를 직접 적용한 뒤, 반드시 에뮬레이터 캡처로 확인한다. VSM `Setter`로 `Auto`/`*` 같은 `GridLength` 문자열을 넣는 방식도 XamlC 단계에서 막힐 수 있다.
- S22 기준 비율 적용을 세로 toolbar에만 넣으면 lowend landscape에서 `SCI` 행이 숫자키 대비 과대해질 수 있다. 가로모드의 `DisplayPanel` 높이, `SCI/DEG/HIST/MEMO/SET` toolbar 행 높이, 관련 font도 S22 기준값을 `ScaleY`로 적용해야 baseline 대비 세로 비율이 유지된다.
- 버튼 하단 기준은 shadow가 아니라 버튼 본체다. 다만 landscape grid row span이나 explicit gap row 구조를 바꾼 뒤 기존 shadow 보정용 음수 bottom margin을 그대로 두면 버튼 본체가 프레임에 잘릴 수 있으므로, 음수 margin은 재검증 없이 유지하지 말고 실제 캡처에서 0행 버튼 본체 하단을 확인한다.
- `MainPage.xaml.cs`에서 모드별 `RowDefinition.Height`를 직접 제어할 때는 `OnSizeAllocated`만 믿으면 안 된다. `SCI`/Basic 토글처럼 viewport 크기가 그대로인 상태에서 `IsPortraitScientificMode`가 바뀌면 row height가 stale 상태로 남아 패널이 겹칠 수 있으므로, 관련 `PropertyChanged`에서도 `ApplyCalculatorContentRows()`를 호출해야 한다.
- 수직 간격 용어: `A`는 프레임 상단↔LCD, 마지막 버튼 본체↔프레임 하단의 프레임 여백을 의미한다. `LCD` 하단↔첫 `SCI`/toolbar/button 행은 버튼 행 사이와 같은 `C` 계열로 본다. shadow는 간격 판정에서 제외한다.
- 계산기 버튼 행 높이 정책: 세로/가로, Basic/SCI 모드 모두에서 버튼 행 높이는 모드 안에서 동일해야 한다. SCI 모드라고 scientific 행, toolbar 행, keypad 행 높이를 따로 두지 않는다. 예외는 `=`처럼 명시적으로 여러 행을 span하는 버튼뿐이며, 간격은 모든 버튼 행 사이에서 동일한 `C`를 유지한다.
- 실기기 baseline 갱신 캡처는 전화/알림/시스템 팝업 오염 여부를 주요 PNG로 반드시 눈검사한다. 개인정보가 들어간 중간 산출물을 만들었으면 최종 baseline 재캡처 후 해당 임시 evidence/backup만 안전 범위 확인 후 삭제하고, 원본 baseline 백업은 보존한다.
- 회전 관련 레이아웃 수정은 첫 세로 화면만 보지 말고 반드시 `portrait → landscape → portrait` 복귀 캡처를 확인한다. MAUI에서 회전 직후 `Height`가 중간값인 상태로 row를 계산하면 버튼 행이 얇게 찌그러지는 stale layout 회귀가 생길 수 있다.
- `Capture-AndroidDeviceMatrix.ps1`는 기존 Debug x64 APK를 재사용할 수 있다. C#/XAML을 수정한 뒤 전체 매트릭스 판정에 쓰려면 먼저 Debug x64 APK를 명시적으로 재빌드하고 APK SHA-256/타임스탬프를 확인한다. 오래된 APK로 캡처하면 코드 수정 효과가 없는 같은 실패가 반복된다.
- APK publish와 SHA-256 확인은 순차 실행한다. publish와 hash 확인을 병렬로 돌리면 hash 명령이 publish 완료 전의 이전 APK를 읽어 stale 해시를 최신 빌드처럼 보고할 수 있다.
- Play Console 업로드용 AAB는 파일명 `*-Signed.aab`만 믿지 말고 반드시 `jarsigner -verify -verbose -certs`로 signer DN을 확인한다. 2026-06-15 기준 기본 publish 산출물 `com.silverbell.retroscicalc-Signed.aab`가 `CN=Android Debug`로 남을 수 있었고, 실제 업로드 후보는 unsigned AAB를 저장소 밖 업로드 키로 별도 서명한 `com.silverbell.retroscicalc-play-upload.aab`였다.
- 매트릭스 캡처에서 `Deploy-AndCapture.ps1`를 서브프로세스로 호출할 때는 현재 매트릭스가 추적 중인 `$serial`을 `-DeviceSerial`로 반드시 넘긴다. Fold/Tablet AVD처럼 `emulator-5554`와 `emulator-5556`가 잠시 함께 보이면 `-Target emulator`만으로는 캡처가 실패하고, 이후 파일 탐색이 같은 날짜 폴더의 오래된 PNG를 주워 stale 분석을 만들 수 있다.
- `adb -e`는 이 프로젝트에서 금지다. 매트릭스/visible 루프 중 두 개 이상의 에뮬레이터가 동시에 떠 있으면 `adb.exe: more than one emulator`가 반복되므로, 모든 ADB 호출은 `-s <serial>` 또는 스크립트의 `-DeviceSerial`로 대상 serial을 명시해야 한다. 자동 캡처/매트릭스는 시작 전 기존 emulator serial을 정리하고, 단일 visible 작업은 stale `DeviceMatrix_*` AVD를 자동 종료한 뒤에도 일반 emulator가 2대 이상이면 serial을 명시한다.
- 패키지명을 `com.silverbell.retroscicalc`로 바꾼 뒤 matrix/캡처 스크립트의 focus 판정에 예전 `com.seongji.retroscicalc`가 남아 있으면 앱이 실제로 focus 상태여도 `app did not gain focus`로 전 모델이 실패한다. 패키지명 변경 작업은 install/launch 경로뿐 아니라 `Wait-SystemStable`, focus polling, report/analyzer helper의 grep 패턴까지 `rg "com\\.seongji\\.retroscicalc|seongji"`로 확인한다.
- portrait 버튼 행 계산은 `CalculatorContent.Height` 같은 자기 자신 row 합계에 의존하면 안 된다. 초기 Basic 화면에서 줄어든 row 합계를 다시 기준으로 삼아 버튼 본체가 4~16dp로 붕괴할 수 있으므로, 부모 host 가용 높이를 기준으로 계산하고 20dp 미만 키 높이는 레이아웃 붕괴로 FAIL 처리한다.
- Android 전체 사이즈 정책에서 영역/좌표/간격은 S22 기준 `scaleX`/`scaleY`를 따르되, 계산기 외곽/LCD/버튼 테두리, divider 선 굵기, corner radius, shadow offset/radius는 고정값이 아니라 `scaleUniform = min(scaleX, scaleY)`로 등방 스케일한다. `scaleX`와 `scaleY`를 따로 적용해 가로/세로 stroke/radius/shadow가 달라지면 실패다.
- 폰트 크기는 고정값으로 두면 안 된다. LCD 창/버튼/toolbar 컨트롤이 S22 기준보다 줄거나 커지면 해당 컨트롤의 스케일된 높이 비율에 맞춰 폰트 크기도 비례 증감해야 한다. 글자 모양 자체를 가로로 찌그러뜨리는 것은 여전히 금지다. 결과 폰트는 상하폭/결과 영역 높이가 좁아질 때만 줄이고, 좌우 폭 부족만으로는 줄이지 않는다.
- Tab S9/tablet landscape는 사용자 확인상 LCD 입력/수식 숫자와 결과 숫자를 일반 S22 비례보다 더 크게 풀 수 있다. 다만 LCD 오른쪽 위 status strip의 `DEG`/`M`은 같은 확대 배율을 타면 하단이 잘릴 수 있으므로 별도 scale/clamp로 분리하고, row weight 변경으로 결과 숫자 위치가 `ratio=FAIL`이 되면 실패 실험으로 되돌린다.
- Android 매트릭스 `Overall: PASS`를 최종 승인으로 보고하지 않는다. 자동 게이트는 버튼 라벨 clipping을 놓칠 수 있으므로, 최종 보고 전 원본 PNG에서 high-risk 버킷(`lowend_compact`, `galaxy_s22_ultra_user`, `zfold7_outer_narrow`, `zfold7_inner_split`, `tab_s9_tablet`)을 직접 열어 버튼 본체 안에 모든 라벨이 들어오는지 확인한다. 예를 들어 `device-zfold7-inner-split-basic-portrait-180125.png`처럼 버튼 텍스트가 잘린 원본이면 숫자 게이트가 PASS여도 FAIL이다.
- LCD 내부 비율 게이트 WARN/FAIL은 숫자만 보고하지 않는다. current 값이 baseline보다 낮거나 높으면 결과 숫자/미니히스토리 줄/LCD 가로바가 위나 아래로 치우쳐 보일 수 있으므로, 원본 PNG에서 보이는 증상을 함께 검수/보고한다.
- LCD 내부 위치성 검수는 1px가 최소 단위다. LCD 가로바, 결과 숫자 상단/하단/중심, 미니 히스토리 줄이 S22 기준 위치보다 벗어났을 때 baseline 쪽으로 1px 이동하면 오차가 줄어드는 상태를 `PASS`로 보고하지 않는다. 반대 방향 1px 이동이 오차를 더 키우고 현재/이전 위치가 가장 가까운 정수 px이면 그 위치가 맞다.
- `lcdMinInkPaddingDp` / `resultBoundsInkPaddingDp` / `lcd=FAIL(boundsInkPad=0)`는 사용자에게 **결과 글자 영역 안쪽 여백**이라고 설명한다. 뜻은 실제 LCD 유리창 하단 여백이 아니라 결과 숫자를 담는 글자 영역 안에서 숫자 획과 영역 위/아래 경계 사이에 남은 여백이다. 대표 증상에는 `resultTextPad`, `bounds`, `metric`, `drift` 같은 내부 용어를 쓰지 않는다. 원본 PNG에서 숫자 아래 LCD 유리창 여백이 보이면 "LCD 하단 패딩 0", "LCD 하단에 붙음"이라고 쓰지 말고, 결과 글자 영역이 타이트하거나 LCD 가로바/결과 숫자가 S22 기준보다 위/아래로 치우친 문제로 분류한다.
- `lcdInkHeightRatio`는 사용자에게 중요한 화면 기준이 아니라 결과 숫자 크기 보조값이다. 대표 증상이나 결론에 "점유율", "글자 영역 안에서 차지함" 같은 표현을 쓰지 않는다. 결과 숫자가 크다/작다라고 말하려면 자동 검수 또는 에이전트가 baseline PNG와 current PNG의 같은 문자열/같은 숫자 모양에서 실제 픽셀 글자 높이를 비교한 결과를 내야 한다. 그 측정값이 없으면 크기 단정은 하지 말고 LCD 가로바/결과 숫자 위치 문제로만 설명한다.
- `lcdInkHeightRatio`는 ratio 전체 verdict를 `FAIL`/`WARN`으로 올리는 게이트가 아니라 JSON에 남는 보조 측정값이어야 한다. 실제 결과 숫자 크기 판정은 별도 `resultDigitPixelHeight`류의 baseline/current 같은 문자열 픽셀 높이 비교가 구현된 뒤에만 한다.
- LCD 내부 위치성 검수의 1px 룰은 "1px 개선 여지가 있으면 PASS가 아니다"라는 뜻이다. 0.5px 이하는 PASS, 2px 이하는 WARN, 2px 초과는 FAIL처럼 severity를 나누되, WARN/FAIL을 사용자에게 정확히 말한다.
- **위치 게이트 PASS가 시각 무결성을 보장하지 않는다.** 잘린 결과 ink가 중앙에 오면 vcenter가 PASS, 절단선이 라벨 경계 밖이면 bottomClip도 PASS가 된다(2026-06-11 xperia — 콤마가 점으로 보이는데 게이트 통과). 글리프 잘림 의심 보고가 오면 위치 메트릭만 보지 말고 ① 고배율(3배) crop 육안 ② `commaTail` 같은 글리프 형태 게이트로 확인한다. 캡처 PNG의 결과 영역 픽셀 측정은 글래스 베젤 가장자리 AA(전폭 어두운 행)와 우측 M= 텍스트가 오염원이므로 제외 로직 없이는 신뢰하지 않는다.
- `LcdDivider`는 사용자 리포트에서 **LCD 가로바**라고 부른다. 검출은 "LCD 안에서 가장 긴 얇은 선"이 아니라 결과 숫자 바로 위의 내부 가로바여야 한다. full-width 미니히스토리/컨테이너 경계가 함께 있으면 결과 숫자 영역보다 위에 있고 결과 숫자 영역 좌우 폭과 정렬되며 결과 숫자 영역에 가장 가까운 후보를 LCD 가로바로 잡는다. 원본 PNG와 XML 분석값이 다르면 후보 선택 오류로 보고 재측정한다.
- Android evidence 폴더의 PNG는 최종 세트만 남긴다. 매트릭스 재시도 후 최종 보고 전에는 최신 `android-device-matrix-runlog.json`의 `portraitBasic`/`portraitSci`/`landscapeBasic`/`landscapeSci`에 기록된 PNG만 보존하고, 같은 날짜 폴더의 이전 PNG는 삭제한다. meta/json/xml/report는 기본 보존한다.
- Android evidence를 정리할 때는 `Remove-Item`으로 바로 삭제하지 않는다. 먼저 현재 APK SHA-256, 최신 runlog 참조 PNG, report/analysis/meta/uidump 보존 대상을 확인하고, 삭제 후보는 같은 날짜 폴더 아래 `_archive-before-cleanup/<HHmmss>/`로 이동한 뒤 검증한다. 어떤 날짜/폴더가 현재 코드의 최종 기준인지 헷갈리면 `docs/quality/ui-evidence/CURRENT_FINAL_EVIDENCE.md` 같은 인덱스를 먼저 갱신하고, 사용자가 명시적으로 archive 삭제를 승인하기 전까지 원본 후보를 보관한다.
- Android 매트릭스 캡처 후에는 `android-device-matrix-report.md`뿐 아니라 `fail-list-YYYY-MM-DD.md`도 항상 만든다. 형식은 `docs/quality/ui-evidence/2026-06-02/fail-list-2026-06-02.md` 기준이며, 최종 게이트 집계, FAIL 클러스터별 PNG/현상 표, 클러스터 요약, 신규/기존 회귀 구분, evidence 절대경로를 포함한다. FAIL이 0건이어도 `FAIL 캡처 없음` 리포트를 남긴다.
- 사용자가 "FAIL이 왜 있냐"라고 지적한 뒤에는 `FAIL`/`WARN`이 남은 리포트를 최종 완료처럼 말하지 않는다. 리포트는 발행할 수 있지만 결론에 "최종 통과 아님 / 중간 상태"를 먼저 적고, 다음 조정 대상과 최신 APK/캡처 기준을 명시한다.
- 전체 매트릭스가 타임아웃되고 누락 slug만 subset으로 보강하면 `android-device-matrix-runlog.json`이 마지막 subset 기준으로 덮일 수 있다. 이 경우 최종 리포트에 runlog가 subset 한정임을 명시하고, 전체 판정은 재생성된 `android-device-matrix-analysis.md/json`과 최신 PNG 파일명 기준으로 설명한다.
- Android 계산기 영역 비교 산출물은 새 evidence에서 `upscale-pairs/`를 만들지 않는다. 고정 기준 crop은 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/calconly/baseline-<mode>-<orientation>-calconly.png`에 두고, evidence 날짜 폴더에는 runlog가 참조하거나 폴더에 남아 있는 emulator PNG에서 계산기 영역을 잘라 baseline 크기로 바로 scale한 `device-<slug>-<mode>-<orientation>-<HHmmss>-scale.png`만 둔다. 파일명에는 `current`나 의미 없는 `baseline`을 넣지 않는다. `baseline-scale-manifest.json`을 non-empty로 남기고, `*-current-calconly.png`/`*-current-upscaled.png`는 새로 만들지 않는다.
- Windows MAUI/WinUI preview PNG는 Android 에뮬레이터 캡처 전 정확 비교용으로 쓰지 않는다. 같은 XAML이라도 Windows handler의 `Entry`/`Label`/`Button` measure, font line-height, shadow/border 렌더, window background/crop이 Android handler와 달라 S22 landscape에서도 LCD/버튼 비율과 상단 crop이 크게 달라질 수 있다. 현재 프로젝트 결정은 Canvas/Skia 전환 폐기이므로, Android에 올리기 전 완전 동일 PNG를 얻기 위해 shared renderer 전환을 다시 제안하지 않는다. 정확 픽셀 증거는 Android emulator/device 캡처로 얻는다.
- 계산기 본체 Canvas/Skia 전환은 하지 않는다. 실제 Android 화면은 native XAML controls 경로를 유지하고, S22 current 보호와 타기종 보정도 native XAML 경로에서 진행한다. `scripts/agent-loop/Render-SkiaCalculatorPreview.ps1` 결과는 비교 증거나 "에뮬레이터 전 거의 확정" 증거로 쓰지 않는다.
- 새 evidence에 `-canvas` 접미사를 붙이지 않는다. `-canvas`는 과거 실험 산출물이나 실제 `SKCanvasView`가 화면을 그린 역사적 캡처를 설명할 때만 쓴다. 현재 native XAML 캡처와 scale 산출물은 `device-<slug>-<mode>-<orientation>-<HHmmss>.png`, `device-<slug>-<mode>-<orientation>-<HHmmss>-scale.png` 규칙을 따른다.
- `*-scale.png`는 current 캡처의 계산기 영역을 S22 baseline calconly 크기로 맞춘 **비례 비교용 산출물**이지 픽셀 동일성 증거가 아니다. 원본 current crop 크기가 baseline frame과 다르면 resampling만으로도 큰 pixel diff가 생긴다. "동일/no-op/pixel identical"을 말하려면 `Compare-PngPair.ps1` 수치를 먼저 보고, `equal=false`이면 analyzer `PASS/WARN`와 별개로 동일하지 않다고 말한다.
- 현재 `SKCanvasView` portrait Basic renderer는 S22 baseline과 픽셀 parity가 확인되지 않았고, 사용자 결정으로 Canvas 전환도 폐기됐다. 계산기 본체용 `CalculatorCanvas`/`CalculatorCanvasView` surface는 XAML에 두지 않는 것이 보호 상태이며, 사용자가 명시적으로 정책을 뒤집기 전에는 다시 추가하지 않는다.
- `Capture-AndroidDeviceMatrix.ps1`/runlog/리포트 파일명에서 새 native XAML 캡처에는 `-canvas` 접미사를 붙이지 않는다. `-canvas`는 과거 Canvas 실험 산출물 설명용으로만 취급한다. 파일명 접미사만 보고 사용자가 렌더링 경로를 판단하므로, 전환되지 않은 슬롯을 `canvas`로 표시하면 증거 해석이 틀어진다.
- `SKCanvasView` 전환 중 `CalculatorContent.Opacity=0`으로 native visual을 숨기는 방식은 uiautomator가 portrait seed/SCI 버튼을 못 찾거나 빈 셸 캡처를 만들 수 있으므로 반복하지 않는다. 현재 정책은 더 강하게, native visual을 유지하고 Canvas 전환 자체를 진행하지 않는 것이다.
- Android 리포트에 PNG/JSON/MD 산출물을 적을 때는 백틱 코드 텍스트가 아니라 같은 evidence 폴더 기준 상대 Markdown 링크(`[file.png](file.png)`)로 남긴다. VS Code Markdown preview에서 사용자가 클릭해 바로 PNG를 열 수 있어야 한다.
- LCD 결과 글자가 잘려 보이는데 보이는 LCD 유리창 하단에는 여유가 있는 경우, 먼저 PNG와 uidump로 결과 글자 영역과 실제 숫자 픽셀 영역을 비교한다. `Analyze-AndroidDeviceMatrix.ps1`의 `lcd` pad는 visible LCD 전체가 아니라 결과 글자 영역 기준의 **결과 글자 영역 안쪽 여백**이므로, 폰트 축소/글자 이동/LCD 창 크기 변경 전에 `LcdContent`/glass 내부 padding이 결과 글자 영역을 불필요하게 짧게 만들었는지 확인한다.
- `LcdResultLabel.TranslationY`를 code-behind에서 방향 전환 후 직접 세팅하면 XAML VisualState의 같은 숫자 조정보다 실제 캡처에서 훨씬 크게 움직일 수 있다. LCD 결과 숫자 위치를 1px 단위로 튜닝할 때는 XAML/VSM 조정과 code-behind 조정을 섞지 말고, 변경 경로 하나를 고정한 뒤 APK hash와 캡처 수치를 비교한다.
- S22 4슬롯을 `FAIL 0`으로 만든 것은 전체 기종 PASS를 뜻하지 않는다. S22는 보호 게이트로 먼저 고정하고, 타기종 LCD 내부 y 보정은 portrait/landscape 및 미니 히스토리/결과 숫자 위치를 분리해서 대표 subset으로 검증한 뒤 전체 matrix를 돌린다.
- 전체 기종을 매번 돌리며 한꺼번에 고치지 않는다. 기본 개선 루프는 한 기종을 선택해 그 기종의 지원 상태를 `FAIL 0`까지 만든 뒤, S22 current와 이미 완료한 기종이 악화되지 않았는지 subset으로 확인하고 다음 기종으로 넘어간다. 완료 기종을 깨는 변경은 실패한 실험으로 보고 되돌린다.
- LCD 내부 y 위치 보정에서 `DisplayGlass.Padding`과 `LcdResultLabel.TranslationY`의 XAML VisualState 고정값을 제거하면 S22 current가 즉시 `FAIL`로 악화될 수 있다. 이 값들은 S22 보호 경로로 취급하고, 타기종 보정은 S22 외 조건에서 별도 적용한다. 새 보정식은 반드시 S22 단독 subset으로 `FAIL 0`을 확인한 뒤 타기종 subset으로 확장한다.
- S22 baseline만 고정하는 것이 아니라 S22 current도 no-op 보호 대상이다. 다른 모델을 PASS로 만들기 위해 S22 current의 VisualState/LCD y 기준값을 다시 조정하지 않는다. S22 subset이 보호 상태(`FAIL 0 / WARN 4`, 더 엄격한 목표가 명시되면 그 목표)보다 나빠지는 변경은 실패한 실험으로 보고 되돌린다.
- 2026-06-07 실험: non-S22 LCD y 보정을 `LcdGlassVerticalPositionCorrection`/`LcdResultVerticalPositionCorrection` 계수와 code-behind 재적용으로 시도했지만 `classic_16x9` 캡처 좌표가 움직이지 않았다. 같은 날 `DisplayGlass.Padding`/`LcdResultLabel.TranslationY`를 ViewModel 바인딩으로 옮기는 시도는 S22 current를 즉시 `FAIL`로 악화시켰다. 따라서 다음 시도는 이 두 경로를 반복하지 말고, S22 VisualState 보호값을 유지하면서 `LcdContent` 내부 row 구조 또는 분석 스크립트의 실제 적용 지점을 별도로 검증한다.
- Android 매트릭스가 AVD 전환에서 오래 멈추면 앱/UI 문제로 추정하지 말고 먼저 `DeviceMatrix_*` raw `qemu-system-x86_64-headless.exe` 잔류, `adb devices` timeout/offline transport, AVD userdata storage full을 분리한다. `INSTALL_FAILED_INSUFFICIENT_STORAGE`는 해당 slug의 `userdata-qemu.img.qcow2`만 확인/정리하고 subset 재시도한다.
- 다른 에이전트가 시작한 `pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 ...` 부모 프로세스가 살아 있으면, 현재 세션에서 emulator/qemu를 죽여도 다음 `DeviceMatrix_*` AVD가 계속 생길 수 있다. 에뮬레이터가 많아 보이거나 slug가 예상과 다르면 `Get-CimInstance Win32_Process`로 `Capture-AndroidDeviceMatrix.ps1` 부모 `pwsh`를 먼저 찾고, 사용자 작업을 끊지 않도록 해당 매트릭스 자식 프로세스 범위만 정리한다.
- `-FastMatrix`는 개발 루프용 빠른 매트릭스다. 캡처 수를 줄이지 않고 지원 기기별 4상태 캡처와 현재 Debug x64 APK 설치를 유지한다(`installSkipped=false`). 속도 개선은 같은 slug AVD 재사용/단일 slug keep-alive에서만 기대하고, full/multi-slug는 여러 AVD를 남기지 않는 순차 안전 모드가 기본이다. 최종 릴리즈 증거와 baseline 갱신은 cold matrix를 사용한다.
- S22만 빠르게 반복 확인할 때는 `scripts/agent-loop/Capture-S22Fast.ps1`를 쓴다. 이 래퍼는 `Capture-AndroidDeviceMatrix.ps1 -Slugs galaxy_s22_ultra_user -FastMatrix`를 호출하는 개발용 warm loop이며, 첫 실행은 AVD가 없으면 cold boot가 들어갈 수 있지만 성공 후 S22 AVD를 살려 둔다. 바로 다음 실행에서 `reusedAvd=true`, `keptAlive=true`, `bootSeconds=0`이면 재사용이 잡힌 것이다. 이것은 최종 cold evidence가 아니므로 최종 판정/릴리즈/baseline 갱신에는 기존 cold matrix를 다시 사용한다.
- 여러 단일 slug FastMatrix를 연속 실행할 때는 각 slug 캡처가 끝난 직후 같은 `DeviceMatrix_*` emulator/qemu 프로세스를 종료한다. 사용자는 메모리 부담을 싫어하므로, 같은 slug를 곧바로 반복할 때가 아니면 keep-alive를 그대로 두지 않는다.
- `lcdInkHeightRatio`나 결과 숫자 크기 보조값은 같은 문자열/같은 숫자 모양의 baseline/current 실제 픽셀 높이 비교가 구현되기 전에는 `FAIL` 게이트로 쓰지 않는다. JSON에는 보존하되 사용자 결론은 `WARN`/보조값으로 설명한다.
- Tablet landscape의 결과 숫자 세로 위치는 `LcdResultLabel.TranslationY` 직접 보정보다 `LcdContent` landscape row weight 쪽 영향이 크다. `TranslationY`가 analyzer bounds를 움직이지 않을 수 있으므로, tablet landscape 보정은 row weight/gap/font scale을 우선 조정하고 subset 캡처로 확인한다.
- Tablet landscape에서 LCD height 자체를 키우면 결과 숫자 위치가 좋아져도 버튼 row gap/key ratio가 악화될 수 있다. 큰 화면 landscape는 LCD height 확대보다 targeted row weight, row gap, font scale 조합으로 조정하고 S22 subset을 먼저 보호한다.
- `legacy_mdpi`처럼 160dpi 계열은 1dp가 실제 1px라 3~4dp짜리 row/column gap 비율이 정수 픽셀 반올림에 크게 흔들린다. 작은 gap의 절대 편차가 1.0dp 이하이면 비율 %가 커도 측정/반올림 범위로 보고, 라벨 잘림/겹침 원본 PNG를 함께 확인한다.
- 세션 검증에서 targeted `--filter` 테스트만 돌리면 전체 스위트 RED를 오래 놓칠 수 있다(2026-06-12 발견: `ThemeServiceStartupTests` 3건 + `XamlBaselineSnapshotTests` 1건이 18일간 RED — 25b56a3가 구현을 삭제하며 테스트 미갱신 + MainPage.xaml 정적 dp 변경 후 snapshot 미재생성). 실질 작업 마무리 게이트에는 mobile 전체 스위트와 Core 전체 스위트를 1회 포함한다(각 ~1초/0.1초라 비용이 없다). MainPage.xaml 정적 dp를 바꾼 세션은 `UPDATE_BASELINE_SNAPSHOT=1` 재생성·커밋을 같이 한다.
- 구현 파일을 삭제/단순화하는 큰 디자인 커밋에서는 그 소스를 텍스트로 검사하는 테스트(`ThemeServiceStartupTests`류 source-assert 테스트)를 같은 커밋에서 갱신하거나 의도를 기록한다. 테스트만 남기고 구현을 지우면 "의도된 단순화"인지 "기능 손실"인지 다음 세션이 판별하는 비용이 커진다.
- `Smoke-Test.ps1` 같은 emulator 자동 조작은 이전 세션의 방향/화면 상태를 신뢰하지 않는다. 시작 직후 portrait를 강제하고, `Back` 키나 고정 좌표보다 `AutomationId` 기반 탭/검증을 우선한다. 현재 메모리 smoke 흐름은 `MS`가 아니라 `M+`로 값을 넣고 LCD `M=` 표시를 확인한다.

## 환경 / 도구 메모리

- Windows에서 Python은 기본적으로 `py` launcher를 사용한다.
- PowerShell 검증식에서 `Where-Object` 안의 명령 호출과 boolean 연산은 괄호로 감싼다.
- PowerShell에서 range 인자는 표현식으로 감싼다. 예: `Select-Object -Index (148..163)`을 사용하고 `Select-Object -Index 148..163`처럼 쓰지 않는다. range 문법 오류가 나면 실제 작업 실패가 아니라 명령 작성 오류로 분리해 수정 재실행한다.
- PowerShell에서 `foreach (...) { ... } | Format-Table`처럼 statement 블록 바로 뒤에 파이프를 붙이지 않는다. 검증/요약 출력은 `$rows=@(); foreach (...) { $rows += ... }; $rows | Format-Table`처럼 먼저 배열에 모은 뒤 별도 문장에서 파이프한다. 파이프 위치 오류가 나면 작업 실패가 아니라 검증 명령 작성 오류로 분리해 수정 재실행한다.
- evidence 루트에 보조 PNG를 생성하는 스크립트의 `-Clean`은 절대 `*.png` 전체 삭제로 작성하지 않는다. 실제 캡처 PNG와 같은 폴더에 두는 경우 삭제 패턴은 `device-*-preview*.png`처럼 산출물 전용 접미사로 좁히고, runlog/manifest가 참조하는 실제 캡처 PNG는 건드리지 않는다.
- 같은 `.csproj`를 대상으로 한 `dotnet test`/빌드는 병렬 실행하지 않는다. Windows/AhnLab 파일 잠금으로 `obj/bin` DLL을 쓰지 못하는 오류가 나면 코드 실패로 보고하지 말고, 병렬 실행 여부를 분리한 뒤 `/nr:false`와 순차 실행으로 재검증한다.
- Galaxy Note 8(Android 9, SM-N950N) cold launch 최적화에서 Release `RunAOTCompilation=false`는 실패 실험이다. 같은 코드에서 `TotalTime`이 약 2.6~2.8초대에서 5.5초대로 악화되고 `MainPage.InitializeComponent`도 크게 느려졌다. Note 8 2초 목표는 AOT 해제가 아니라 첫 화면 XAML/native view tree 축소, mode-specific layout lazy/deferred attachment, 버튼/셸 shadow 비용 같은 첫 draw 경로를 줄이는 방향으로 접근한다. 2026-06-09 실험에서 첫 portrait basic 렌더 전 landscape/scientific 패널을 `CalculatorContent`에서 제거하고 SCI/가로 전환 때 복원하는 deferred panel은 `TotalTime`을 약 2.6초대에서 2.0초선(`2115/1999/1984ms`)까지 줄였다.
- Note 8 같은 구형 Android에서 첫 화면이 나온 뒤 계산기 그래픽이 살짝 움직이면, 숨김/지연 표시부터 하지 말고 시작 직후 전체 `ApplyCalculatorContentRows()`가 예약 실행되는지와 `SetViewportSize()` 중간 `PropertyChanged`가 레이아웃을 중복 적용하는지 먼저 확인한다. LCD만 재측정하면 되는 지연 refresh에서 버튼/셸 전체 row를 다시 적용하면 첫 프레임 이후 시각적 이동이 생길 수 있다.
- 첫 화면 흔들림을 블랙/빈 화면 유지로 숨기지 않는다. 사용자가 지적한 증상은 앱을 force-stop/닫은 뒤 첫 실행에서 기본 화면이 나타나는 순간의 자리잡기 움직임이므로, `CalculatorShell Opacity=0`/reveal 지연보다 첫 `OnSizeAllocated`의 viewport 높이를 이용한 동기 row 계산, 첫 XAML row 기본값 정렬, `QueueLcdContentRefresh` 같은 60/240ms 지연 LCD 재배치 제거를 우선한다.
- `MainViewModel`의 파생 표시 문자열이 bool 상태와 값 상태를 함께 의존하면, bool이 이미 같은 값인 상태에서 내부 값만 바뀌는 연산에도 `OnPropertyChanged(nameof(...Text))`를 직접 보내야 한다. 예: `MemoryIndicatorText`는 `HasMemoryRegister`가 계속 `true`인 `M+`/`M-` 반복에서도 갱신 알림이 필요하다.
- `=`를 누르기 전 LCD 결과는 코어 `calculator.Display`가 아니라 `MainViewModel.GetDisplayText()`의 `TryPreviewExpression(Expression)` 결과일 수 있다. 입력 중인 식에서 `M+`/`MS`/`M-` 같은 side-effect 키를 처리한 뒤 화면을 갱신할 때는 미리보기 경로를 보존해야 `2+3 -> M+`가 `0`으로 떨어지지 않는다.
- 메모리 레지스터는 `decimal` 범위 값뿐 아니라 화면에 표시되는 과학표기/근사값도 사용자 관점의 저장 대상이다. `M+`/`MS`/`MR`/앱 재시작 회귀 테스트에는 `10^100 -> 1E+100` 같은 decimal overflow 케이스를 포함한다.

## 메모리 관리 규칙

- 저장할 것: 사용자 선호, 반복 수정 요청, 안정적인 프로젝트 운영 규칙, 재발 가능한 실수, 검증 습관, 오래 유지될 환경 사실.
- 저장하지 않을 것: 임시 작업 상태, PR/issue/commit 번호, 일회성 캡처 결과, 실행 로그 요약, 비밀값, 토큰, 일주일 안에 stale 될 가능성이 큰 사실.
- 절차가 길거나 재사용 가치가 높으면 이 문서가 아니라 로컬 스킬 또는 `docs/solutions/`로 승격한다.
