---
name: project-memory-loop
description: Use when an agent needs durable project memory; when the user says remember, 기억, 메모리, 다음에도, 반복 실수, same mistake, project memory, 프로젝트 로컬 지침/스킬, or asks Codex/Claude to share memory; when starting substantial work in this repository; when the agent itself made or noticed a reusable mistake; when finishing work that discovered a stable preference, environment fact, workflow rule, verification habit, or reusable lesson that should persist for future Codex and Claude sessions.
---

# Project Memory Loop

## Overview

Use repository files as the shared memory layer for Codex and Claude. Make durable facts explicit, reviewable, versionable, and available to both agents.

## Memory Store

Read `docs/agents/project-memory.md` as the SSOT before applying or updating project memory. If the file is missing, create it from `references/project-memory-template.md`.

## Start Of Work

1. Read `docs/agents/project-memory.md`.
2. Apply only memory entries relevant to the current request.
3. Prefer existing project rules in `AGENTS.md`, `CLAUDE.md`, `docs/agents/`, and local skills when they are more specific than memory.
4. If memory conflicts with direct user instruction, follow the direct instruction and consider updating memory if the change is durable.
5. You do not need the user to say "remember" before using this skill; use it proactively when a durable lesson is discovered.

## What To Save

Save concise durable facts that will reduce future correction or rediscovery:

- User preferences and recurring corrections.
- Stable project workflows, safety constraints, and verification habits.
- Environment facts that are costly to rediscover.
- Repeated regressions and protected behaviors.
- Agent mistakes or user corrections that are likely to repeat.
- Reusable lessons that do not deserve a larger `docs/solutions/` writeup.

Do not save transient task progress, PR numbers, temporary TODOs, one-off command output, stale screenshots, secrets, tokens, or anything likely to be wrong within a week.

## Update Rules

- Write memory documents in Korean by default.
- Keep code identifiers, paths, commands, API names, model names, and UI labels in their original spelling.
- Add dates only when the date matters for freshness or provenance.
- Keep entries short, declarative, and scoped.
- Put procedural details in local skills or `docs/solutions/` when they exceed a few bullets.
- Keep Codex and Claude skill copies behaviorally identical after updates.

## Finish Of Work

Before final wrap-up on substantial work:

1. Decide whether the session produced a durable memory.
2. If yes, update `docs/agents/project-memory.md` without waiting for a separate user instruction.
3. If the lesson is broader than a memory entry, use the existing `ce-compound` / `docs/solutions/` flow instead.
4. Verify the memory file exists and has no obvious stale or secret content.
5. Report the exact changed paths.

## Scope

The project memory SSOT remains `docs/agents/project-memory.md` for Codex/Claude continuity.
