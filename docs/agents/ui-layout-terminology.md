# UI 레이아웃 용어집

이 문서는 계산기 UI 디자인을 Codex와 Claude가 같은 말로 이해하기 위한 공용 용어 SSOT다. 사용자가 `main-basic-portrait.png` 또는 `main-basic-landscape.png` 기준으로 디자인을 바꾸자고 말하면, 아래 용어를 우선 적용한다.

기준 이미지:

- Portrait basic: [main-basic-portrait.png](../quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/main-basic-portrait.png)
- Landscape basic: [main-basic-landscape.png](../quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/main-basic-landscape.png)
- 같은 용어는 `main-sci-portrait.png`, `main-sci-landscape.png`에도 동일하게 적용한다.

용어 표시 PNG:

- Portrait 용어 표시: [ui-layout-terminology-portrait.png](ui-layout-terminology-portrait.png)
- Landscape 용어 표시: [ui-layout-terminology-landscape.png](ui-layout-terminology-landscape.png)

## 용어 표시 이미지

![Portrait 용어 표시](ui-layout-terminology-portrait.png)

![Landscape 용어 표시](ui-layout-terminology-landscape.png)

## 핵심 원칙

- 같은 구조는 portrait/landscape에서 같은 이름으로 부른다.
- `LCD` 기준은 내부 글자나 안쪽 유리가 아니라 기본적으로 `LCD outer frame`이다.
- 버튼 기준은 shadow가 아니라 실제 보이는 `Button body`다.
- `테두리`라는 말만 단독으로 쓰지 않는다. 반드시 `Outer shell stroke`, `LCD stroke`, `Button stroke`처럼 대상을 붙인다.
- `여백`이라는 말만 단독으로 쓰지 않는다. 반드시 `A gap`, `C gap`, `Column gap`, `Frame band`, `LCD content padding`처럼 대상을 붙인다.
- shadow는 시각 효과이며, gap/size 판정 기준에서 제외한다.

## 영역 용어

| 용어 | 한글 별칭 | 의미 | Portrait/Landscape 공통 여부 |
|---|---|---|---|
| `App viewport` | 앱 캡처 전체 영역 | 상태바/내비게이션을 포함한 전체 screenshot 영역 | 공통 |
| `Calculator shell` | 계산기 본체 | 둥근 계산기 외곽 전체 덩어리 | 공통 |
| `Outer shell stroke` | 계산기 외곽선 | `Calculator shell`의 바깥 테두리 선 두께 | 공통 |
| `Inner shell stroke` | 계산기 안쪽 외곽선 | shell 안쪽에 보이는 보조 테두리/선 | 공통 |
| `Frame band` | 프레임 띠 | `Calculator shell` 안에서 LCD와 버튼 영역을 둘러싸는 배경 띠/inset 영역 | 공통 |
| `LCD outer frame` | LCD 외곽 프레임 | LCD 창 전체 외곽. 검은/짙은 베젤과 그 외곽 테두리 포함 | 공통 |
| `LCD stroke` | LCD 테두리 | LCD 외곽 프레임의 테두리/베젤 선 두께 | 공통 |
| `LCD glass` | LCD 유리 | LCD 안쪽 실제 표시 배경 영역 | 공통 |
| `LCD content` | LCD 표시 내용 | `DEG`, mini history, divider, 결과 숫자 등 LCD 안의 내용 | 공통 |
| `Keypad area` | 버튼 배치 영역 | 버튼들이 놓이는 전체 grid 영역 | 공통 |
| `Button body` | 버튼 본체 | shadow를 제외한 실제 둥근 버튼 면 | 공통 |
| `Button stroke` | 버튼 테두리 | 버튼 본체 외곽선 | 공통 |
| `Button shadow` | 버튼 그림자 | 버튼 아래/옆의 그림자. 계측 기준에서 제외 | 공통 |
| `Button label` | 버튼 글자 | 버튼 안의 텍스트/기호/아이콘 | 공통 |

## 간격 용어

| 용어 | 의미 | 계측 기준 |
|---|---|---|
| `Top A gap` | 프레임 안쪽 상단에서 `LCD outer frame` 상단까지의 세로 간격 | `Calculator shell` 안쪽 기준선 → `LCD outer frame` top |
| `Bottom A gap` | 마지막 버튼 행의 `Button body` 하단에서 프레임 안쪽 하단까지의 세로 간격 | 마지막 `Button body` bottom → `Calculator shell` 안쪽 기준선 |
| `C gap` | 버튼 행 사이의 표준 세로 간격 | 위 row `Button body` bottom → 아래 row `Button body` top |
| `LCD-to-first-row C gap` | LCD와 첫 버튼 행 사이 C | `LCD outer frame` bottom → 첫 row `Button body` top |
| `Row C gap` | 버튼 행 사이 C | 위 row `Button body` bottom → 아래 row `Button body` top |
| `Column gap` | 같은 행 버튼 사이 좌우 간격 | 왼쪽 `Button body` right → 오른쪽 `Button body` left |
| `Frame inset` | shell 안쪽에서 LCD/버튼 레이아웃까지 들어온 거리 | frame band의 좌/우/상/하 inset |
| `LCD content padding` | LCD glass 안에서 글자/내용까지의 내부 여백 | `LCD glass` edge → `LCD content` |

주의:

- 사용자가 `LCD와 버튼 간격`이라고 말하면 기본적으로 `LCD-to-first-row C gap`으로 해석한다.
- 사용자가 `버튼 간격`이라고 말하면 문맥에 따라 `Row C gap` 또는 `Column gap`을 확인한다.
- 사용자가 `상하 여백`이라고 말하면 기본적으로 `Top A gap`과 `Bottom A gap`을 뜻한다.
- 현재 기준에서 `Top A gap`과 `Bottom A gap`은 같은 A 계열로 맞추고, `LCD-to-first-row C gap`은 버튼 행 사이 `Row C gap`과 같은 C 계열로 맞춘다.
- `Frame band`와 `A gap`은 다르다. `Frame band`는 shell 내부의 띠/배경 영역 전체 개념이고, `A gap`은 그중 상단/하단 기준선 사이의 계측값이다.

## 크기와 두께 용어

| 용어 | 의미 |
|---|---|
| `Shell size` | `Calculator shell` 전체 width/height |
| `LCD outer size` | `LCD outer frame` 전체 width/height |
| `LCD glass size` | `LCD glass` width/height |
| `Button body size` | `Button body` width/height |
| `Button row height` | 한 버튼 행의 `Button body` 높이 |
| `Stroke thickness` | 외곽선/테두리 두께. 대상 이름과 함께 쓴다 |
| `Corner radius` | 둥근 모서리 반경. 대상 이름과 함께 쓴다 |
| `Font size` | 글자 크기 |

대상별 예:

- `Outer shell stroke thickness`
- `LCD stroke thickness`
- `Button stroke thickness`
- `LCD corner radius`
- `Button corner radius`

## Landscape 전용 보조 용어

Landscape도 공통 용어를 그대로 쓰되, 첫 행 구조를 명확히 하기 위해 아래 보조 용어를 쓴다.

| 용어 | 의미 |
|---|---|
| `Landscape first button row` | landscape에서 LCD 바로 아래 첫 버튼 행. Basic에서는 `SCI/DEG/HIST/MEMO/SET/()/xʸ/√/π` 행 |
| `Landscape keypad grid` | landscape 전체 버튼 grid |
| `Landscape equal-height rows` | landscape에서 `=`처럼 span하는 버튼을 제외한 모든 `Button body` 높이가 같아야 한다는 규칙 |
| `Landscape operator column` | landscape 오른쪽의 연산/AC/등호 쪽 열 |

Landscape에서 `LCD-to-first-row C gap`은 `LCD outer frame` 하단에서 `Landscape first button row`의 `Button body` 상단까지다.

## Scientific 모드 보조 용어

| 용어 | 의미 |
|---|---|
| `SCI toolbar row` | `SCI+`, `DEG`, `HIST`, `MEMO`, `SET` 같은 모드/도구 버튼 행 |
| `Scientific function rows` | `sin/cos/tan/log/ln`, `x²/1/x/...` 같은 과학 함수 버튼 행 |
| `Numeric keypad rows` | 숫자와 사칙연산 중심의 버튼 행 |

SCI 모드에서도 `SCI toolbar row`, `Scientific function rows`, `Numeric keypad rows`의 버튼 높이는 같은 모드 안에서 동일한 `Button row height` 정책을 따른다. 예외는 `=`처럼 명시적으로 여러 행을 span하는 버튼뿐이다.

## 자주 쓰는 요청 문장

좋은 요청 예:

- "`main-basic-portrait.png` 기준으로 `LCD outer size`의 height를 키우고, `LCD stroke thickness`는 유지해줘."
- "`LCD-to-first-row C gap`은 유지하고 `Button body height`만 줄여줘."
- "`Frame band`를 줄이되 `Top A gap`과 `Bottom A gap`은 동일하게 맞춰줘."
- "`main-basic-landscape.png`에서 `Landscape first button row`와 숫자 row의 `Button row height`가 같은지 봐줘."
- "`Column gap`은 유지하고 `Button body width`만 키워줘."

피해야 할 요청/보고 표현:

- "테두리 키워줘" → 어떤 테두리인지 불명확. `Outer shell stroke`/`LCD stroke`/`Button stroke` 중 하나로 말한다.
- "LCD 크기 바꿔줘" → `LCD outer size`인지 `LCD glass size`인지 확인한다.
- "간격 줄여줘" → `A gap`, `C gap`, `Column gap`, `LCD content padding` 중 하나로 말한다.
- "버튼 기준으로 맞춰줘" → shadow 포함인지 불명확. 이 프로젝트에서는 기본적으로 shadow 제외 `Button body` 기준이다.

## Analyzer 용어 연결

| Analyzer/리포트 표현 | 이 문서 용어 |
|---|---|
| `A/C gap` | `Top A gap`, `Bottom A gap`, `LCD-to-first-row C gap`, `Row C gap` |
| `LCD clipping` | `LCD content`가 `LCD glass`/결과 영역 안에서 잘리는지 |
| `key size` | `Button body size` |
| `label clipping` | `Button label`이 `Button body` 안에서 잘리는지 |
| `rowGapOverKeyHeight` | `Row C gap / Button row height` |
| `columnGapOverKeyWidth` | `Column gap / Button body width` |
| `lcdWidthRatio`, `lcdHeightRatio` | `LCD outer size / Calculator shell 또는 기준 crop size` |
| `lcdInsetLeftOverTopInset` | `Frame inset`의 좌측/상단 비율 |

## 변경 규칙

- 새 UI 용어가 필요하면 이 문서를 먼저 갱신하고, `AGENTS.md`, `CLAUDE.md`, Android QA 스킬의 링크가 계속 유효한지 확인한다.
- 자동 분석 스크립트의 컬럼명이나 리포트 문구를 바꿀 때는 이 문서의 용어와 충돌하지 않게 한다.
- 사용자 보고서는 이 문서의 용어를 우선 사용하되, 처음 한 번은 한글 별칭을 함께 적는다.
