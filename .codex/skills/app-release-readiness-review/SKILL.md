---
name: app-release-readiness-review
description: Use when the user asks whether this app is ready for Google Play release, asks for a launch readiness review, Play Store checklist, release-blocker review, or an app quality review. Separates administrative Play Store readiness from product quality readiness.
---

# App Release Readiness Review

이 프로젝트의 계산기 앱을 출시해도 되는지 평가할 때 사용한다.

평가는 항상 두 갈래로 분리한다.

1. `Administrative Release Readiness`
2. `Product Quality Readiness`

정책/스토어 등록 행정 문제와 앱 동작 품질 문제를 섞지 않는다. 둘 중 하나라도 차단 이슈가 있으면 출시 보류가 될 수 있다.

## 최신성 규칙

Google Play 정책, Play Console 요구사항, target API 요구사항, 스토어 등록 규칙은 바뀔 수 있다. 행정 준비도를 최종 판단할 때는 Google/Android/Play Console 공식 자료로 최신 요구사항을 확인한다. 인터넷 확인이 불가능하면 해당 항목은 `Unverified`로 표시한다.

## 프로젝트 맥락

이 프로젝트는 .NET MAUI Android 계산기 앱이다. 디바이스 작업은 저장소 SSOT를 따른다.

- 빌드, 설치, 실행, 종료, 삭제, 패키지 목록, 캡처는 `scripts/agent-loop/Deploy-AndCapture.ps1`를 사용한다.
- 갤럭시 폰 출시 설치 확인은 `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/` 아래 Release ARM64 signed APK를 우선한다.
- 중요한 UI 동작은 가능하면 에뮬레이터에서 확인하고, 사용자가 폰 업그레이드/설치를 요청하면 갤럭시에서도 확인한다.

## 출력 요약

모든 리뷰는 아래 요약으로 시작한다.

- `Overall Release Decision`: `Ready`, `Ready With Notes`, `Hold`, `Not Ready`
- `Administrative Readiness`: 100점 만점 점수와 판정
- `Product Quality Readiness`: 100점 만점 점수와 판정
- `Release Blockers`: 짧은 목록 또는 `None found`
- `Unverified Items`: 짧은 목록 또는 `None`

판정 기준:

- `Ready`: 알려진 차단 이슈 없음, 선택적 개선만 남음.
- `Ready With Notes`: 출시 가능하지만 비차단 개선이 남음.
- `Hold`: 특정 차단/미확인 항목을 해결하면 출시 가능성이 높음.
- `Not Ready`: 핵심 기능, 정책, 안정성, 릴리스 산출물 준비가 부족함.

## Administrative Release Readiness

스토어/출시 행정 준비를 별도로 평가한다.

- 앱 식별 정보: package id, 앱 이름, 런처 아이콘, version name/code, 서명.
- 릴리스 산출물: signed Release APK/AAB, ABI, target/min SDK, 설치 호환성.
- Play Console 자산: 짧은 설명, 전체 설명, 스크린샷, feature graphic, 앱 카테고리.
- 정책 문서: 개인정보처리방침 URL, 권한, 데이터 보안, 광고 선언, 계정 삭제 요구 여부.
- 등급/배포: 콘텐츠 등급, 대상 연령, 국가, 가격, 앱 접근 안내.
- 테스트/리뷰: 내부/비공개 테스트 준비, 릴리스 노트, 테스터 안내.
- 컴플라이언스 위험: 민감 권한, 데이터 수집 불일치, 오해 소지 설명, Release 빌드 크래시 위험.

행정 이슈마다 심각도를 붙인다.

- `Blocker`: 제출 불가 또는 정책 거절 가능성이 큼.
- `High`: 심사 지연 또는 사용자에게 보이는 스토어 문제가 될 가능성이 큼.
- `Medium`: 출시 전 수정 권장.
- `Low`: polish 또는 문서 개선.

## Product Quality Readiness

앱 자체 품질을 별도로 평가한다.

- 계산기 핵심 정확성: 사칙연산, scientific 함수, 각도 모드, 메모리 기능, 수식 편집, 오류 처리.
- 반복 회귀 보호: 특히 `=` 후 새 수식 입력, 커서/편집 모드, 히스토리 메모 편집, 미니 히스토리 정렬, CSV 인코딩/시간 형식, 메모리 히스토리 표시.
- UI 품질: 세로/가로 레이아웃, LCD 간격, 버튼 정렬, 텍스트 겹침, 터치 영역, 시각 일관성.
- 사용성: 일반 워크플로, 발견 가능성, undo/back 동작, 히스토리 사용/편집/삭제, 설정/내보내기 흐름.
- 데이터 무결성: 히스토리 저장, 메모 저장, 메모리 상태, 내보내기 내용, CSV Excel 호환성.
- 성능: cold start, 계산 입력 반응, 히스토리 렌더링, Release 빌드 반응성.
- 안정성: 실행, 회전, 히스토리 확장, export/share, 설정 이동에서 크래시 없음.
- 접근성/호환성: 글자 가독성, 의미 라벨, 터치 크기, 에뮬레이터와 갤럭시 동작.

## Regression And Tradeoff Risks

항상 리스크 섹션을 포함한다. 수정 제안이나 출시 판단마다 기존 동작 중 무엇이 깨질 수 있는지 말한다.

반복 회귀로 언급된 아래 동작은 특히 보호한다.

- `=`를 누른 뒤 숫자/연산자를 입력하면 의도한 새 수식 입력 흐름으로 가야 하며, 편집/커서 모드에 갇히면 안 된다.
- 히스토리 메모 편집은 현재 계산 메모 경로와 확장 히스토리 연필 경로 모두 동작해야 한다.
- 메모리 히스토리 항목은 전체 히스토리와 CSV에는 보여야 하지만 미니 히스토리를 오염시키면 안 된다.
- CSV는 Excel에서 사칙연산 기호와 메모를 보존해야 한다.
- 가로/세로 레이아웃 수정은 텍스트 겹침이나 하단 버튼 줄 어긋남을 만들면 안 된다.

## Verification Matrix

의미 있는 리스크마다 검증 행을 포함한다.

| Risk | Verification | Status |
| --- | --- | --- |
| 깨질 수 있는 기존 동작 | 테스트 명령 또는 수동 디바이스 시나리오 | Pass/Fail/Unverified |

가능하면 자동 회귀 테스트를 우선한다. 시각/디바이스 전용 동작은 수동 확인으로 표시한다.

## Evidence Rules

- 최신 검증 근거 없이 출시 가능하다고 단정하지 않는다.
- 정확한 명령, 테스트 개수, 빌드/설치 결과, APK 경로, 스크린샷, 수동 확인 시나리오를 적는다.
- 실행하지 않은 확인은 `Unverified`로 표시한다. 추정으로 통과 처리하지 않는다.
- 발견 사항은 출시 영향 순서로 정렬한다: blocker, high, medium, low.
