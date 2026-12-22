---
id: 19
title: Every project enables nullable reference types
status: accepted
date: 2026-12-08
deciders:
- Philippe Matray
tags:
- subject:build
---

# Every project enables nullable reference types

## Context and Problem Statement

A project without nullable reference types hides null bugs the compiler could report.

## Decision Outcome

Every project sets `Nullable` to `enable`.

```virgil
checks:
  - id: nullable
    msbuild-property:
      name: Nullable
      equals: enable
```

## Consequences

- A `Directory.Build.props` at the root satisfies every project at once.
- A value computed by MSBuild (`$(`) is `unknown`.
- Ported from github-toolkit `ghs-repo-scan`.
