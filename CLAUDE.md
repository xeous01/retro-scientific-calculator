# CLAUDE.md

이 저장소에서 작업하는 모든 코딩 에이전트(Claude Code, Codex, 그 외)는 **동일한 진입점**을 따른다. 두 에이전트가 같은 요청에 같은 방식으로 응답해야 한다.

본 파일은 라우팅 인덱스다. 실제 룰은 `docs/agents/` 아래 SSOT 문서에 있다. SSOT가 바뀌면 두 에이전트의 행동도 같이 바뀐다.

## 라우팅 인덱스

| 사용자 요청 / 작업 영역 | SSOT |
|---|---|
| 빌드, 설치, 실행, 캡처, 앱 종료/삭제, 매트릭스, AVD config, FastDeploy 회귀, stale snapshot | [docs/agents/emulator-loop.md](docs/agents/emulator-loop.md) |
| 출시 준비도 평가 (Play Store 출시 가능?, 행정/품질 분리 평가) | [docs/agents/release-readiness.md](docs/agents/release-readiness.md) |
| 작업 정리, 액기스 유지, 무엇을 지우고 무엇을 남길지 | [docs/agents/cleanup-policy.md](docs/agents/cleanup-policy.md) |
| 계산기 UI 디자인 용어, LCD/테두리/버튼/간격 명칭, portrait/landscape 공통 레이아웃 용어 | [docs/agents/ui-layout-terminology.md](docs/agents/ui-layout-terminology.md) |
| Canvas/Skia 전환 금지, native XAML 유지, Windows MAUI preview 폐기 | [docs/agents/skia-single-renderer-migration.md](docs/agents/skia-single-renderer-migration.md) |
| 버전업, 수익화, Pro 안내/결제 도입 정책 | [docs/agents/versioning-policy.md](docs/agents/versioning-policy.md) |
| Codex/Claude 공용 장기 메모리, 반복 실수 방지, 사용자 선호/프로젝트 운영 기억, "프로젝트 로컬 지침/스킬" 정리 | [docs/agents/project-memory.md](docs/agents/project-memory.md) |
| "다음에 뭐 해?", "계획 중 남은 게 뭐야?", "이어서 작업해", "인수인계", "직전 세션 요약", "Codex/Claude 어디까지 했는지" — 세션 간 인수인계와 살아있는 백로그 | [docs/agents/handoff.md](docs/agents/handoff.md) |
| 알려진 회귀와 그 해결책 | [docs/solutions/](docs/solutions/) |

## 스킬 라우팅

| 사용자 요청 | 스킬 |
|---|---|
| "에뮬레이터에 올려줘", "확인해줘", "빠르게 봐줘", "갤럭시 S22 기준", "전체 폰 캡처" — Android UI 확인/캡처/분석 | [.claude/skills/android-emulator-fast-loop/SKILL.md](.claude/skills/android-emulator-fast-loop/SKILL.md) |
| Android 캡처 판정, LCD 잘림, 버튼 과밀/협소, “문제없음?” 확인 | [.claude/skills/android-ui-visual-qa/SKILL.md](.claude/skills/android-ui-visual-qa/SKILL.md) |
| 기종 간 비례 스케일 동일성 검증 ("비율 동일?", "다른 기종 디자인 같아?", "다른 해상도 같은 디자인?", baseline-vs-current 비율 편차) | [.claude/skills/baseline-ratio-compare/SKILL.md](.claude/skills/baseline-ratio-compare/SKILL.md) |
| "출시 가능?", "출시 전 점검", "앱 평가" | [.claude/skills/app-release-readiness-review/SKILL.md](.claude/skills/app-release-readiness-review/SKILL.md) |
| 갤럭시(또는 임의 실기기) 30분 검증 | [.claude/skills/galaxy-30min-verify/SKILL.md](.claude/skills/galaxy-30min-verify/SKILL.md) |
| "기억해", "메모리에 남겨", "다음에도", "반복 실수", "Codex/Claude 메모리", "프로젝트 로컬 지침/스킬", 또는 에이전트가 작업 중 재발 가능한 실수/교훈을 발견한 경우 | [.claude/skills/project-memory-loop/SKILL.md](.claude/skills/project-memory-loop/SKILL.md) |

## 프로젝트 안전 가드 (본문 잔존 항목)

이 항목들은 라우팅과 무관하게 본 파일에 유지한다 — 다른 SSOT에 자연스럽게 들어가지 않는 프로젝트 단위 안전 규칙이다.

- 사용자 글로벌 룰(`~/.codex/AGENTS.md`, `~/.claude/CLAUDE.md`)을 항상 함께 적용한다. 이 파일에는 이 프로젝트 전용 예외와 SSOT만 둔다.
- 전역 `Automatic Memory Capture` 원칙을 이 프로젝트에서는 [docs/agents/project-memory.md](docs/agents/project-memory.md), `project-memory-loop` 스킬, `docs/solutions/`로 실행한다. 실질적인 작업을 시작할 때는 현재 요청에 관련된 장기 메모리만 적용하고, 작업 중 재발 가능한 실수, 반복 수정, 안정적인 프로젝트 운영 규칙, 검증 습관, 오래 유지될 환경 사실을 발견하면 마무리 전에 이 문서 또는 `docs/solutions/`를 갱신할지 스스로 판단한다.
- 계산기 UI 디자인을 논의할 때는 [docs/agents/ui-layout-terminology.md](docs/agents/ui-layout-terminology.md)의 용어를 따른다. `테두리`, `LCD`, `간격`, `버튼`처럼 모호한 표현은 `Outer shell stroke`, `LCD outer frame`, `LCD stroke`, `Button body`, `A gap`, `C gap`, `Column gap` 등으로 구체화한다.
- 단일 디바이스/visible 루프는 [scripts/agent-loop/Deploy-AndCapture.ps1](scripts/agent-loop/Deploy-AndCapture.ps1)을 통해서만 하고, Android UI 확인/캡처/분석은 기본적으로 [scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1](scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1) 매트릭스/subset을 사용한다. visible 에뮬레이터 빠른 재실행이나 deploy timing 확인을 명시한 경우에만 `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment`를 쓴다. 느린 루프는 `fallbackUsed`, `syncSeconds`를 포함한 `last-run.json` timing으로 분리한다. `adb`/`aapt`를 직접 호출해 루프를 흉내내지 않는다. 사용자가 명시적으로 "수동으로 adb …"라고 했을 때만 예외.
- XAML/dp/레이아웃 계산 변경 직후에는 가능하면 `scripts/agent-loop/Verify-LayoutSpec.ps1` Tier 0 게이트를 먼저 실행한다. 이 게이트는 에뮬레이터 없이 계산값 drift와 S22 current 보호값을 확인하지만, Android PNG 픽셀 증거를 대체하지 않는다. 기하 후보를 더 좁혀야 하면 `scripts/agent-loop/Measure-LayoutOracle.ps1 -Slug <slug> -Mode <basic|sci> -Orientation <portrait|landscape>`를 실행한다. Layout Oracle v1의 trusted 범위는 `representativeColumnGapDp`와 `representativeRowGapDp`뿐이며, `lcdToFirstRowGapDp`, A gap, LCD 가로바/결과 숫자/ink 위치는 advisory 또는 Android 캡처 필수로 취급한다.
- 단일 visible 루프에서 `-Target emulator`인데 에뮬레이터가 없으면 `Deploy-AndCapture.ps1`가 기본 AVD `CalcPreview_Pixel6Pro`를 한 번 부팅하고, 이미 1대가 있으면 재사용해 `last-run.json`에 `emulatorReused`/`emulatorBootSeconds`를 기록한다.
- `adb -e`는 금지한다. 매트릭스/visible 루프 중 여러 에뮬레이터가 동시에 떠 있을 수 있으므로 모든 ADB 호출은 `-s <serial>` 또는 스크립트의 `-DeviceSerial`처럼 명시 대상 serial을 사용해야 한다. 자동 캡처/매트릭스는 시작 전 기존 emulator serial을 자동 종료한 뒤 대상 AVD를 boot한다. 단일 visible 루프는 `-DeviceSerial`이 없을 때 stale `DeviceMatrix_*` headless AVD를 자동 종료하고, 일반 visible emulator가 2대 이상 남으면 임의 선택하지 말고 serial을 명시한다.
- 확인용으로 에뮬레이터/폰에 올리는 요청에서 이미 맞는 ABI의 APK가 있고 코드/리소스가 바뀌지 않았다면 새 빌드를 하지 말고 `-SkipBuild`로 기존 APK를 재사용한다. 사용자가 "현재 코드로 새로 빌드"를 요구했거나 APK가 없거나 stale/wrong ABI이면 빌드한다.
- 매트릭스 캡처는 SSOT의 안정화 게이트를 통과해야 한다. `SurfaceFlinger` 응답, ANR focus 부재, 앱 focus 유지(캡처 직전)를 3회 연속 확인하지 못한 PNG는 비교 증거로 쓰지 않는다.
- Android 전체 사이즈 대응의 기준 원본은 `galaxy_s22_ultra_user` / SM-S908N / 커밋 `fef64ce`다. S22 Ultra의 baseline 증거 산출물은 기본 읽기 전용이며 일반 수정 루프에서 덮어쓰지 않는다. 다만 전체 사이즈 검증에는 S22 Ultra **현재 코드 비교 캡처**를 포함해, 현재 코드가 S22 기준을 깨뜨렸는지 사용자가 볼 수 있게 한다. 다른 지원 화면은 S22 Ultra 기준을 `scaleX`, `scaleY`로 각각 독립 적용하는 **non-uniform scale** 정책을 따른다. 영역/좌표/간격은 X/Y 비율을 따르고, 계산기 라운드 외곽 테두리, LCD 테두리, 버튼 테두리, divider 선 굵기, 계산기/LCD/버튼 radius, shadow offset/radius는 모두 `scaleUniform = min(scaleX, scaleY)`로 등방 스케일한다. 계산기 외곽 셸 ↔ LCD 외곽 테두리 사이 frame band inset(셸 padding)도 테두리처럼 `scaleUniform`로 등방 스케일한다(가로/세로 inset 폭이 같아야 하며 `scaleX`/`scaleY`를 따로 적용해 비등방 inset을 만들지 않는다; LCD 글래스 내부 텍스트 padding은 제외). 폰트 크기는 LCD 창/버튼/toolbar 컨트롤 크기가 줄거나 커짐에 비례해 증감해야 하며, LCD 폰트는 LCD 영역 높이 비율, 버튼/toolbar/scientific key 폰트는 해당 버튼 행 높이 비율을 따른다. 단, `Lcd_Result` 결과 폰트는 상하폭/결과 영역 높이가 좁아질 때만 줄이고 좌우 폭 부족만으로는 줄이지 않는다. LCD 내부 위치성 검수(`LcdDivider`, 결과 ink, mini history row 등)는 1px를 최소 단위로 하며, baseline 쪽 1px 이동이 오차를 줄일 수 있으면 PASS가 아니다. 같은 모델 안에서 계산기 라운드 외곽 테두리, LCD 창 테두리, 버튼 테두리는 각각 가로선/세로선 굵기가 같아야 하며, `scaleX`/`scaleY`를 따로 적용해 비등방 stroke/radius/shadow를 만들면 안 된다. 텍스트 glyph 크기/폭은 `scaleX`나 `scaleY`로 찌그러뜨리지 않는다. **강한 A/C gap 룰:** 모든 지원 방향/모드에서 LCD 기준은 안쪽 유리나 결과 텍스트가 아니라 LCD 외곽 패널/테두리이며, 버튼 기준은 shadow가 아니라 실제 버튼 본체다. `Top A`/`Bottom A`는 프레임 안쪽 여백 대칭으로 계측하고, `LCD 외곽 하단 → 첫 버튼 행 본체 상단` gap은 버튼 row 사이와 같은 `C gap`으로 계측한다. 모든 C gap은 S22 baseline의 해당 row gap에 `scaleY`를 적용하고, 같은 행의 버튼 column gap은 S22 baseline의 해당 gap에 `scaleX`를 적용한다. 이 gap 룰은 자동 분석 게이트에 포함해야 하며, 눈대중 PASS로 낮출 수 없다. 가로모드에서는 같은 모델 안에서 `=` 버튼을 제외한 모든 버튼 높이가 같아야 하며, `SCI`/`DEG`/`HIST`/`MEMO`/`SET`도 이 동일 높이 규칙에 포함한다. Z Flip 접힘 cover는 실행하지 않고, Z Fold outer/inner는 **세로모드만 지원**하며 가로모드는 `unsupported_by_policy`다. Fold/Tablet에서 계산기+히스토리 split을 만들지 않는다. 자세한 정책은 SSOT `docs/agents/emulator-loop.md` 9장/11장을 따른다.
- **Tab S9/tablet landscape LCD 폰트 보호 룰:** `tab_s9_tablet` 가로모드에서는 LCD 입력/수식 숫자와 결과 숫자를 S22 일반 비례보다 더 크게 풀 수 있지만, 조건은 tablet landscape 전용이어야 하며 S22 current를 건드리면 안 된다. LCD status strip의 `DEG`/`M`은 입력/수식 숫자 확대 배율과 분리해 하단 잘림을 막는다. 결과 숫자 행 weight 변경으로 `lcdResultTopOverLcdHeight`가 S22 기준에서 1px 이상 나빠지거나 `ratio=FAIL`이 되면 실패한 실험으로 되돌린다. 검증은 `Verify-LayoutSpec.ps1` → Debug x64 APK hash 확인 → `tab_s9_tablet -FastMatrix` 원본 PNG에서 `DEG` 하단 확인 → S22 subset 보호 확인 순서로 한다.
- **S22 current no-op 보호 룰:** 전체 사이즈 수정 중 S22 baseline만 보호하는 것이 아니라 `galaxy_s22_ultra_user` 현재 코드 캡처도 보호한다. 다른 기종을 맞추기 위해 S22 current의 shell/LCD/버튼/간격/폰트/테두리/LCD 내부 y 위치를 재조정하지 않는다. `DisplayGlass.Padding`, `LcdResultLabel.TranslationY`, `LcdContent` row 정의처럼 S22 4슬롯을 `FAIL 0 / WARN 4`로 복구한 VisualState/LCD y 값은 S22 보호 경로로 취급한다. 이 값을 바꾸거나 제거하는 변경, 또는 S22 subset이 기존 보호 상태보다 나빠지는 변경은 실패한 실험으로 보고 되돌린다. 타기종 보정은 반드시 S22 외 조건/분기에서만 적용하고, 먼저 S22 단독 subset으로 `FAIL 0` 유지 확인 후 대표 실패 기종 subset으로 확장한다.
- **한 기종씩 완성 룰:** 전체 기종을 매번 돌리며 한꺼번에 고치지 않는다. 기본 개선 루프는 한 기종을 골라 그 기종의 지원 상태를 `FAIL 0`까지 만든 뒤, S22 current와 이미 완료한 기종이 악화되지 않았는지 subset으로 확인하고 다음 기종으로 넘어가는 방식이다. 다른 기종을 고치기 위해 S22 또는 완료 기종을 깨뜨리는 변경은 실패한 실험으로 보고 되돌린다. 전체 매트릭스는 여러 기종이 각각 잠긴 뒤 최종 회귀 확인 또는 사용자의 명시 요청 때만 돌린다.
- **Canvas/Skia 전환 금지 룰:** 계산기 본체를 `SKCanvasView`/SkiaSharp 단일 renderer로 전환하지 않는다. 실제 Android 화면은 native XAML controls 경로를 유지하며, 계산기 본체용 `CalculatorCanvas`/`CalculatorCanvasView` surface를 XAML에 두지 않는다. 에뮬레이터 전 완전 동일 PNG를 만들기 위해 Canvas/Skia 전환을 재개하지 말고, 정확 픽셀 증거는 Android emulator/device 캡처로 얻는다. 자세한 정책은 SSOT `docs/agents/skia-single-renderer-migration.md`를 따른다.
- `lcdMinInkPaddingDp`, `resultBoundsInkPaddingDp`, `lcd=FAIL(boundsInkPad=0)`는 사용자 리포트에서 **결과 글자 영역 안쪽 여백**이라고 표현한다. 뜻은 실제 LCD 유리창 하단 여백이 아니라 결과 숫자를 담는 글자 영역 안에서 숫자 획과 영역 경계 사이에 남은 여백이다. 대표 증상 문장에는 `resultTextPad`, `boundsInkPad`, `metric`, `bounds` 같은 내부 용어를 쓰지 말고, 필요한 경우 상세 표나 괄호 안에만 병기한다. 원본 PNG에서 숫자 아래 LCD 유리창 여백이 보이면 "LCD 하단 여백/패딩 0"으로 보고하지 말고, 결과 글자 영역이 타이트하거나 LCD 가로바/결과 숫자의 S22 기준 위치가 어긋난 문제로 분리해 설명한다.
- `lcdInkHeightRatio`는 사용자에게 중요한 화면 기준이 아니라 **결과 숫자 크기 보조값**이다. 대표 증상이나 결론에 "점유율", "글자 영역 안에서 차지함" 같은 표현을 쓰지 않는다. 결과 숫자가 크다/작다라고 말하려면 자동 검수 또는 에이전트가 baseline PNG와 current PNG의 같은 문자열/같은 숫자 모양에서 실제 픽셀 글자 높이를 비교한 결과를 내야 한다. 그 측정값이 없으면 크기 단정은 하지 말고 LCD 가로바/결과 숫자 위치 문제로만 설명한다.
- `LcdDivider`는 사용자 리포트에서 **LCD 가로바**라고 부른다. 검출은 LCD 안의 "가장 긴 얇은 선"이 아니라 결과 숫자 바로 위의 내부 가로바를 기준으로 한다. 후보가 여러 개이면 결과 숫자 영역보다 위에 있고 결과 숫자 영역 좌우 폭과 정렬되며 결과 숫자 영역에 가장 가까운 선을 선택한다. 원본 PNG에서 보이는 LCD 가로바와 XML 분석값이 다르면 후보 선택 오류로 보고 재측정한다.
- **세션을 마치기 전에 [docs/agents/handoff.md](docs/agents/handoff.md)를 갱신한다.** Codex와 Claude 모두 이 룰을 따른다. 한 에이전트가 한 단계를 끝낸 뒤 다음 에이전트(같은 도구든 다른 도구든)가 사용자에게 다시 묻지 않고 그대로 이어 작업할 수 있게 하기 위함이다. 갱신 시점은 사용자에게 "끝났다 / 다음 뭐 할까?" 식으로 보고하기 직전. 갱신 형식과 4섹션(직전 세션 요약 / 현재 상태 / 백로그 / 컨텍스트) 규칙은 handoff.md 본문의 "갱신 규칙" 절을 따른다.
- S22 Ultra baseline PNG의 잠긴 위치는 [docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/](docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/)다. 디렉터리명의 `2026-05-25` datestamp는 폴더 식별자일 뿐이며, baseline 잠금 시점은 git history(`git log -- <파일>`)로 추적한다. 의도된 baseline 갱신은 **이 디렉터리의 파일을 덮어쓰는 방식**으로 한다(새 datestamp 폴더를 만들지 않는다). 사용자가 명시적으로 새 캡처 기준으로 baseline을 다시 설정하라고 했을 때만 갱신하며, 매번 픽셀 diff(`Compare-PngPair.ps1`)로 의도된 변경임을 확인한 뒤 덮어쓴다. XAML setter 변경이 동반되면 `BaselineSnapshot.json`도 `UPDATE_BASELINE_SNAPSHOT=1`로 재생성해 같이 커밋한다.
- 갤럭시 실기기에 앱/APK를 넣으라는 빠른 확인 요청은 Debug ARM64 embedded signed APK 설치로 처리한다. 기본 경로는 `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug`이며, Debug ARM64 빌드는 `-p:EmbedAssembliesIntoApk=true`를 포함해야 한다. 기존 Debug ARM64 APK가 있고 코드/리소스가 바뀌지 않았으면 `-SkipBuild`를 붙인다. 사용자가 "Release", "배포용", "스토어용", "최종 호환성 확인"을 명시한 경우에만 Release ARM64 signed APK를 만든다. 에뮬레이터용 `android-x64` Debug APK는 갤럭시 ARM64에 설치할 수 없다.
- 갤럭시 실기기 검증에서 density/해상도 override, 내비게이션 모드 변경, 개발자 옵션성 설정 변경은 금지한다. 다만 UI 검증에 필요한 세로/가로 전환은 사용자가 허용한 작업으로 보고 에이전트가 수행해도 된다. `capture -Both -Target galaxy`처럼 회전 설정을 임시로 바꾸는 경우에는 캡처 후 원래 회전 설정을 복구한다. 앱 내부 버튼 탭(SCI/과학 버튼 등)은 허용한다.
- 매 호출 결과는 [.agent-loop/last-run.json](.agent-loop/)에 기록된다. 새 세션 시작 시 이 파일을 먼저 읽어서 직전 상태를 파악한다.
- Android 계산기 영역 비교 산출물은 고정 baseline crop과 evidence root의 scale PNG만 쓴다. baseline crop은 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/calconly/baseline-<mode>-<orientation>-calconly.png`에 고정하고, evidence 날짜 폴더에는 runlog가 참조하는 Android 캡처 PNG에서 계산기 영역을 잘라 baseline 크기로 바로 scale한 `device-<slug>-<mode>-<orientation>-<HHmmss>-scale.png`와 `baseline-scale-manifest.json`만 생성한다. 새 evidence에는 `-canvas`, `current`, 의미 없는 `baseline`을 넣지 않으며, `upscale-pairs/`, `*-current-calconly.png`, `*-current-upscaled.png`를 만들거나 보존하지 않는다.
- `docs/quality/ui-evidence/<날짜>/` 아래 매트릭스 산출물(PNG, meta, uidump, runlog, report)은 시점 검증 자료이므로 함부로 수정하지 않는다.

## 변경 동기화

`AGENTS.md`와 본 파일은 함께 갱신한다. 라우팅 인덱스가 어긋나면 Codex와 Claude의 진입점이 달라진다.
