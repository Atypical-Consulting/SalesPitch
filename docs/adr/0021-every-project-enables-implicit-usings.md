---
id: 21
title: Every project enables implicit usings
status: accepted
date: 2026-12-08
deciders:
- Philippe Matray
tags:
- subject:build
---

# Every project enables implicit usings

## Context and Problem Statement

Projects that differ on implicit usings need different boilerplate.

## Decision Outcome

Every project sets `ImplicitUsings` to `enable`.

```virgil
checks:
  - id: implicit-usings
    msbuild-property:
      name: ImplicitUsings
      equals: enable
```

## Consequences

- A `Directory.Build.props` at the root satisfies every project at once.
- A value computed by MSBuild (`$(`) is `unknown`.
- Ported from github-toolkit `ghs-repo-scan`.
