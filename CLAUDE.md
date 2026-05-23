# CLAUDE.md

이 저장소에서 작업하는 모든 코딩 에이전트(Claude Code, Codex, 그 외)는 **동일한 진입점**을 따른다. 두 에이전트가 같은 요청에 같은 방식으로 응답해야 한다.

본 파일은 라우팅 인덱스다. 실제 룰은 `docs/agents/` 아래 SSOT 문서에 있다. SSOT가 바뀌면 두 에이전트의 행동도 같이 바뀐다.

## 라우팅 인덱스

| 사용자 요청 / 작업 영역 | SSOT |
|---|---|
| 빌드, 설치, 실행, 캡처, 앱 종료/삭제, 매트릭스, AVD config, FastDeploy 회귀, stale snapshot | [docs/agents/emulator-loop.md](docs/agents/emulator-loop.md) |
| 출시 준비도 평가 (Play Store 출시 가능?, 행정/품질 분리 평가) | [docs/agents/release-readiness.md](docs/agents/release-readiness.md) |
| 작업 정리, 액기스 유지, 무엇을 지우고 무엇을 남길지 | [docs/agents/cleanup-policy.md](docs/agents/cleanup-policy.md) |
| 알려진 회귀와 그 해결책 | [docs/solutions/](docs/solutions/) |

## 스킬 라우팅

| 사용자 요청 | 스킬 |
|---|---|
| "에뮬레이터에 올려줘", "확인해줘", "빠르게 봐줘" — 단일 AVD Debug 빠른 루프 | [.claude/skills/android-emulator-fast-loop/SKILL.md](.claude/skills/android-emulator-fast-loop/SKILL.md) |
| "출시 가능?", "출시 전 점검", "앱 평가" | [.claude/skills/app-release-readiness-review/SKILL.md](.claude/skills/app-release-readiness-review/SKILL.md) |
| 갤럭시(또는 임의 실기기) 30분 검증 | [.claude/skills/galaxy-30min-verify/SKILL.md](.claude/skills/galaxy-30min-verify/SKILL.md) |

## 프로젝트 안전 가드 (본문 잔존 항목)

이 항목들은 라우팅과 무관하게 본 파일에 유지한다 — 다른 SSOT에 자연스럽게 들어가지 않는 프로젝트 단위 안전 규칙이다.

- 사용자 글로벌 룰(`~/.codex/AGENTS.md`, `~/.claude/CLAUDE.md`)을 항상 함께 적용한다. 이 파일에는 이 프로젝트 전용 예외와 SSOT만 둔다.
- `dotnet publish`, `adb install`, `adb shell`, `adb exec-out`, `aapt dump badging`을 **직접 호출하지 않는다**. 모든 호출은 [scripts/agent-loop/Deploy-AndCapture.ps1](scripts/agent-loop/Deploy-AndCapture.ps1)을 통해서만 한다. 사용자가 명시적으로 "수동으로 adb …"라고 했을 때만 예외.
- 갤럭시 실기기에 앱/APK를 넣으라는 요청은 Release ARM64 signed APK 설치로 처리한다. 기본 경로는 `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release`이며, 사용자가 디버깅용/Debug APK/universal APK를 명시하지 않는 한 갤럭시에는 Debug APK나 multi-ABI APK를 안내하지 않는다. 설치 APK는 `bin\Release\<tfm>\android-arm64\*-Signed.apk`를 우선 보고한다.
- 매 호출 결과는 [.agent-loop/last-run.json](.agent-loop/)에 기록된다. 새 세션 시작 시 이 파일을 먼저 읽어서 직전 상태를 파악한다.
- `docs/quality/ui-evidence/<날짜>/` 아래 매트릭스 산출물(PNG, meta, uidump, runlog, report)은 시점 검증 자료이므로 함부로 수정하지 않는다.

## 변경 동기화

`AGENTS.md`와 본 파일은 함께 갱신한다. 라우팅 인덱스가 어긋나면 Codex와 Claude의 진입점이 달라진다.
