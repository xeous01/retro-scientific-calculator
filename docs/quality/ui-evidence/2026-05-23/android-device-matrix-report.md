# Android Device Matrix Report — 2026-05-23 (Headless 모드 적용)

**빌드**: Debug self-contained APK (`-p:EmbedAssembliesIntoApk=true`, `-p:RuntimeIdentifier=android-x64`).
**APK**: `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-x64/com.seongji.retroscicalc-Signed.apk`.
**매트릭스 실행**: 2026-05-23 13:18 ~ 13:57 KST, **총 39.3분**, 무인 1회 **헤드리스 부팅**.
**적용본**: Phase 3 LCD 가로 복구 + 매트릭스 안정성 fix (A1 dump cap + A2 ANR 30s 대기 + A3 SurfaceFlinger 검증 + B AVD 4096M 상향) + **신규: `-no-window` 헤드리스 기본**.
**총 모델**: 9 / **성공**: **9** / **실패**: 0 / **사용자 개입**: **0** / **사용자 화면 가림**: **없음 (emulator GUI 창 안 뜸)**.

## 헤드리스 검증 결론

**사용자가 매트릭스가 도는 39분 동안 다른 작업을 자유롭게 할 수 있었다.** 모든 9개 AVD가 `headless` 모드(즉 `-no-window` flag)로 부팅됐고, 콘솔 로그의 `booting ... (no-snapshot-load, skip-adb-auth, headless)` 라인으로 모드 확인. screencap이 Android frame buffer에서 직접 가져오므로 캡처 36장 모두 정상 생성.

## 안정성 메트릭

| 지표 | 1차 GUI 매트릭스 (10:46 KST, fix 적용 후 첫 실행) | 2차 헤드리스 매트릭스 (13:18 KST, 이번) | 변화 |
|---|---|---|---|
| 모드 | GUI (창 뜸, 사용자 화면 가림) | **헤드리스 (창 안 뜸)** | 사용자 작업 방해 0 |
| 9/9 완료 시간 | 30.4분 | **39.3분** | **+8.9분** (헤드리스 GPU 가속 감소 trade-off) |
| 9/9 status=ok | 9/9 | **9/9** | 무인성 유지 |
| 사용자 개입 | 0회 | **0회** | 동등 |
| ANR 발생 | 18회 (9 AVD × 2) | 18회 (9 AVD × 2) | 동등 |
| ANR round 1 자동 복구 | 18/18 | **16/18** | 헤드리스에서 약간 더 오래 걸림 |
| ANR round 2 + 'Wait' 탭 사용 | 0회 | **2회** (pixel_7a, xperia) | 가드 fallback 작동 확인 |
| AVD당 dump 호출 | 7/AVD (9 AVD 모두) | 7~9/AVD (7개 7회, pixel_7a 8회, xperia 9회) | ANR round 2 간 AVD에서 dump +1~2 |

**해석**: 헤드리스에서 emulator의 host GPU 직접 렌더가 약해져 SystemUI 스레드가 좀 더 자주 backlog에 빠진다. round 1(30s) 대기로 16/18은 풀렸지만 2개는 round 2까지 필요. 가드의 'Wait' 탭 fallback이 무인성을 그대로 보장.

## 매트릭스 종합 표 (9 모델 × 4 캡처 = 36장)

각 모델당 4장: portrait Basic (pB) / portrait SCI+ (pS) / landscape Basic (lB) / landscape SCI+ (lS).

| 슬러그 | dp (Portrait) | pB | pS | lB | lS | dump | ANR 복구 | Verdict |
|---|---|---|---|---|---|---|---|---|
| `lowend_compact` | 360×800 | [pB](device-lowend-compact-basic-132110-current.png) ✅ | [pS](device-lowend-compact-sci-132119-current.png) ✅ | [lB](device-lowend-compact-basic-132137-current.png) ✅ | [lS](device-lowend-compact-sci-132129-current.png) ✅ | 7 | round 1 × 2 | ✅ Pass |
| `pixel_7a_compact` | 360×800 | [pB](device-pixel-7a-compact-basic-132537-current.png) ✅ | [pS](device-pixel-7a-compact-sci-132548-current.png) ✅ | [lB](device-pixel-7a-compact-basic-132629-current.png) ✅ | [lS](device-pixel-7a-compact-sci-132548-current.png) ✅ | 8 | round 1 + (round 2 + Wait) | ✅ Pass (가드 fallback 작동) |
| `pixel_8_standard` | 411×892 | [pB](device-pixel-8-standard-basic-133001-current.png) ✅ | [pS](device-pixel-8-standard-sci-133014-current.png) ✅ | [lB](device-pixel-8-standard-basic-133038-current.png) ✅ | [lS](device-pixel-8-standard-sci-133027-current.png) ✅ | 7 | round 1 × 2 | ✅ Pass |
| `samsung_s24_ultra_dense` | 456×988 | [pB](device-samsung-s24-ultra-dense-basic-133405-current.png) ✅ | [pS](device-samsung-s24-ultra-dense-sci-133414-current.png) ✅ | [lB](device-samsung-s24-ultra-dense-basic-133433-current.png) ✅ | [lS](device-samsung-s24-ultra-dense-sci-133424-current.png) ✅ | 7 | round 1 × 2 | ✅ Pass |
| `xperia_1v_long_21x9` | 411×960 | [pB](device-xperia-1v-long-21x9-basic-133916-current.png) ✅ | [pS](device-xperia-1v-long-21x9-sci-133927-current.png) ✅ | [lB](device-xperia-1v-long-21x9-basic-133949-current.png) ✅ | [lS](device-xperia-1v-long-21x9-sci-133939-current.png) ✅ | 9 | (round 1+2 + Wait) + round 1 | ✅ Pass (가드 fallback 작동) |
| `zflip6_cover_square` | 378×392 | [pB](device-zflip6-cover-square-basic-134331-current.png) ⚠️ | [pS](device-zflip6-cover-square-sci-134342-current.png) ⚠️ | [lB](device-zflip6-cover-square-basic-134400-current.png) ⚠️ | [lS](device-zflip6-cover-square-sci-134352-current.png) ⚠️ | 7 | round 1 × 2 | ⚠️ 문서 미지원 (Welcome dialog 한계, 이전과 동일) |
| `zfold7_outer_narrow` | 376×924 | [pB](device-zfold7-outer-narrow-basic-134802-current.png) ✅ | [pS](device-zfold7-outer-narrow-sci-134813-current.png) ✅ | [lB](device-zfold7-outer-narrow-basic-134840-current.png) ✅ | [lS](device-zfold7-outer-narrow-sci-134827-current.png) ✅ | 7 | round 1 × 2 | ✅ Pass |
| `zfold7_inner_split` | 842×934 | [pB](device-zfold7-inner-split-basic-135200-current.png) ✅ | [pS](device-zfold7-inner-split-sci-135210-current.png) ✅ | [lB](device-zfold7-inner-split-basic-135229-current.png) ✅ | [lS](device-zfold7-inner-split-sci-135221-current.png) ✅ | 7 | round 1 × 2 | ✅ Pass |
| `tab_s9_tablet` | 934×1495 | [pB](device-tab-s9-tablet-basic-135631-current.png) ✅ | [pS](device-tab-s9-tablet-sci-135642-current.png) ✅ | [lB](device-tab-s9-tablet-basic-135704-current.png) ✅ | [lS](device-tab-s9-tablet-sci-135654-current.png) ✅ | 7 | round 1 × 2 | ✅ Pass |

**합계: ✅ 8 Pass × 4 = 32장 + ⚠️ 1 문서 미지원 × 4 = 4장. 36장 모두 확보.**

## 적용된 변경 사항

### 코드
- [scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1](../../../scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1):
  - `param`에 `[switch]$Headed` 추가.
  - emulator 부팅 args에 기본 `-no-window` 추가, `-Headed` 시 omit.
  - 콘솔 로그에 `headless`/`headed` 표시.

### 룰 박힘 (4곳 동기화)
- [docs/agents/emulator-loop.md](../../agents/emulator-loop.md):
  - 섹션 0 (절대 규칙): "헤드리스 금지" → "단일 AVD 개발 루프는 헤드리스 금지, 무인 매트릭스는 기본 헤드리스, `-Headed` 플래그 override."
  - 섹션 9.3 (매트릭스 실행): 헤드리스 기본 명시 + `-Headed` 플래그 사용 예시.
- [CLAUDE.md](../../../CLAUDE.md): 헤드리스 룰 분기 + 매트릭스 단락에 헤드리스 한 줄.
- [AGENTS.md](../../../AGENTS.md): 동일 동기화.
- [.claude/skills/android-emulator-fast-loop/SKILL.md](../../../.claude/skills/android-emulator-fast-loop/SKILL.md): 매트릭스 보조 섹션에 헤드리스 한 줄.
- `.codex/skills/android-emulator-fast-loop/SKILL.md`: 동일 동기화.

## 사용자 제약 충족 검증

| 사용자 제약 | 결과 |
|---|---|
| **매트릭스 실행 중 emulator 창 안 뜨기** | ✅ 모든 9 AVD `headless` 모드로 부팅, 사용자 화면 가림 0. |
| **무인 완주** | ✅ 사용자 개입 0회, 9/9 OK. |
| **ANR 발생 시 자동 복구** | ✅ 16/18 round 1, 2/18은 round 2 + 'Wait' 탭으로 가드 fallback 작동. |
| **재현성** | ✅ 1차 GUI 30.4분 / 2차 헤드리스 39.3분, 둘 다 9/9 OK. |

## Trade-off 분석

| 항목 | GUI (이전) | Headless (이번) | 평가 |
|---|---|---|---|
| 사용자 데스크탑 가림 | 9개 emulator 창이 차례로 뜸 | 안 뜸 | **헤드리스 압승** |
| 총 시간 | 30.4분 | 39.3분 (+8.9분) | GUI가 더 빠름 (GPU 직접 렌더 효과) |
| 부팅 안정성 | 9/9 round 1 자동 복구 | 7/9 round 1, 2/9 round 2 필요 | GUI가 약간 더 안정 |
| 무인성 | 100% | 100% (가드 fallback 포함) | 동등 |

**결론**: 헤드리스가 사용자 경험 측면에서 명확히 우위. 시간 +9분은 사용자가 그 시간 동안 다른 작업을 할 수 있다는 점에서 충분히 받아들일 trade-off. 가드(ANR 30s 대기 → 'Wait' 탭 fallback)가 헤드리스에서도 무인성을 그대로 보장함이 검증됨.

## 향후 개선 후보 (이번 작업 범위 밖)

- 헤드리스에서 ANR round 2 빈도 줄이기: AVD `hw.gpu.mode`를 `host` → `swiftshader_indirect`로 명시(이미 host지만 헤드리스에서 fallback 가능). 또는 boot 후 settle 22s → 30s 시도 (시간 +90s).
- 매트릭스 시간 단축 목표 시: snapshot 1회 저장 후 재사용 (stale ANR 위험 트레이드).
- 병렬 2 AVD 실행 (호스트 자원 위험).

## 종료 조건 충족

- [x] `Capture-AndroidDeviceMatrix.ps1`에 `-no-window` 기본 + `-Headed` override 적용.
- [x] SSOT + CLAUDE.md + AGENTS.md + 양쪽 스킬에 단일 AVD vs 매트릭스 헤드리스 분기 룰 박힘.
- [x] 매트릭스 9/9 OK, 사용자 개입 0회, emulator 창 안 뜸.
- [x] 리포트 작성 (헤드리스 검증 + SCI/SCI+ verdict + 안정성 메트릭 포함).

## 부속 파일

- 36장 PNG (9 모델 × 4 캡처).
- 36 UI dump XML + 36 meta JSON.
- 실행 로그: [android-device-matrix-runlog.json](android-device-matrix-runlog.json).
- 콘솔 로그: [.agent-loop/matrix-2026-05-23-headless.log](../../../.agent-loop/matrix-2026-05-23-headless.log).
- SSOT (헤드리스 룰 박힘): [docs/agents/emulator-loop.md](../../agents/emulator-loop.md) (섹션 0, 9, 10).
