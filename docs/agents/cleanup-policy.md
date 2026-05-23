# Cleanup Policy — SSOT

작업 정리 / 액기스 유지 규칙. `AGENTS.md`/`CLAUDE.md`가 이 문서를 가리킨다.

## 0. 적용 시점

- 반복 최적화, 디버깅, UI 실험이 한 단락 끝났을 때
- 사용자가 "정리 진행해줘", "필요 없는 거 삭제", "프로젝트 청소"라고 했을 때
- PR을 만들기 직전 깨끗한 base가 필요할 때

## 1. 삭제 대상

다음은 정리 대상으로 본다.

- 중간 계획서 / 임시 브레인스토밍 산출물 (`docs/plans/*`, `docs/superpowers/*`)
- 실험용 파일, 일회성 스크립트
- 참조되지 않는 첨부 파일 (이미지, 임시 캡처)
- 임시 로그 파일 (`.agent-loop/*.log` 중 최신 1개 외, 잘못된 인코딩으로 생성된 stdout 리다이렉트 산출물)
- 빈 폴더 (특히 위 삭제 후 남은 고아 디렉토리)

## 2. 보존 대상

다음은 정리 명목으로 함부로 건드리지 않는다.

- 실제 동작을 바꾸는 코드 (`src/`)
- 회귀를 막는 테스트 (`tests/`)
- 프로젝트 SSOT 문서 (`docs/agents/*`)
- Codex/Claude 양쪽 로컬 스킬 (`.claude/skills/*`, `.codex/skills/*`)
- 재사용 가능한 해결 지식 문서 (`docs/solutions/*`)
- 매트릭스 / Smoke 시점 검증 자료 (`docs/quality/ui-evidence/<날짜>/`, `docs/quality/smoke/<날짜>.md`)
- Play Store 행정 문서 (`docs/play-store/*`)

## 3. 절차

1. **참조 확인**: 삭제 후보가 다른 곳에서 참조되지 않는지 `rg <파일명>` 또는 `git grep <파일명>`으로 확인.
2. **삭제 실행**: 추적 파일은 `git rm -v`, untracked는 `rm -v`.
3. **빈 폴더 제거**: `find . -type d -empty -not -path "./.git/*" -not -path "*/obj/*" -not -path "*/bin/*"` 으로 고아 빈 폴더 확인 후 `rmdir`.
4. **검증**: 관련 테스트 또는 전체 테스트를 실행. 빌드가 깨지지 않는지 확인.
5. **커밋**: 정리는 별도 커밋으로 분리. 다른 의도 변경과 섞지 않는다. 메시지는 `chore: ...` 접두.

## 4. 양쪽 에이전트 동기화

Codex와 Claude가 같은 정리 기준을 따르도록 `AGENTS.md`와 `CLAUDE.md`의 내용은 함께 맞춘다. 본 SSOT가 변경되면 양쪽 진입점이 자동으로 같은 정리 정책을 적용한다.

## 5. 예외

- `docs/quality/ui-evidence/<날짜>/` 폴더는 시점 검증 자료다. 같은 날짜에 새 매트릭스를 다시 받기 위해 사용자가 명시적으로 "이전 거 다 지우고 다시"라고 했을 때만 [docs/agents/emulator-loop.md](emulator-loop.md) 9.5절 절차로 삭제한다.
- `.agent-loop/last-run.json`은 세션 간 상태 공유 파일이라 삭제 금지.
- `obj/`, `bin/` 아래 빈 폴더는 MSBuild 산출물이라 정리 대상이 아니다. 다음 clean 빌드에서 자동 정리된다.
