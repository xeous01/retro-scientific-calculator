---
name: android-ui-visual-qa
description: Use when reviewing Android calculator screenshots, matrix captures, UI fit, LCD clipping, button sizing, or claims that captured UI is OK/problem-free.
---

# Android UI Visual QA

## Core Rule

Never call an Android UI capture "OK" from the screenshot alone. First read the matrix numeric gates:

- `docs/quality/ui-evidence/<date>/android-device-matrix-analysis.json`
- `docs/quality/ui-evidence/<date>/android-device-matrix-analysis.md`
- related `*.meta.json` and `*-uidump.xml` when a row is unclear

The numeric verdict is a floor. A human/LLM visual pass may raise severity, but must not downgrade `FAIL` or `WARN` to OK.

## Protected Behaviors

- LCD result text must not touch or clip against its result area.
- LCD text height over 80% of the result area is at least `WARN`; over 90% is `FAIL`.
- Calculator key buttons below 44dp width or height are `FAIL`; 44-48dp is `WARN`.
- Key overlap or gaps below 2dp are `FAIL`; tight 2-4dp gaps are `WARN`.
- SCI+ captures must visibly contain scientific keys.
- Galaxy S22 / `pixel_7a_compact` is the baseline shape for portrait, landscape, portrait SCI+, and landscape SCI+.

## Review Language

If any numeric gate is `FAIL`, the overall capture is `FAIL`.
If any numeric gate is `WARN` and none are `FAIL`, the capture is at best `WARN`.
Do not write "문제없음", "OK", "통과", or "good" for a capture with `WARN`/`FAIL`. State the exact gate and the visible symptom.

## Workflow

1. Run or read `Analyze-AndroidDeviceMatrix.ps1` output for the evidence date.
2. Open the screenshot only after reading the numeric verdict.
3. Explain user-visible impact: LCD text clipping, cramped buttons, overlap, missing SCI keys, or excessive scaling drift.
4. Recommend fixes in priority order.
