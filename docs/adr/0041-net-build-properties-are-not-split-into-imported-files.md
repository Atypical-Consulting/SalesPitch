---
id: 41
title: .NET build properties are not split into imported files
status: accepted
date: 2026-12-12
deciders:
- Philippe Matray
tags:
- subject:build
---

# .NET build properties are not split into imported files

## Context and Problem Statement

Older repositories spread their build properties over a folder of `.props` files (`build/dotnet/common.props`, `packaging.props`, `code-analysis.props`…) that `Directory.Build.props` pulls in with `<Import>`. A reader has to follow every import to know what a project builds with, a file that nothing imports keeps looking like configuration, and Virgil reads only the csproj and the nearest `Directory.Build.props`: a property that lives behind an `<Import>` is `unknown` for ADRs `0019` to `0023`, so the repository can never pass them.

## Decision Outcome

The root `Directory.Build.props` declares every shared build property and item itself, grouped by `Label`ed `PropertyGroup` and `ItemGroup`, and imports no other file.

```virgil
scope:
  stack: dotnet
checks:
  - id: build-props-no-import
    file-matches: { file: Directory.Build.props, pattern: '\A(?![\s\S]*<Import\b)' }
```

## Consequences

- Fix by moving each imported file's groups into `Directory.Build.props`, in import order so a later value still wins, then deleting the imported files and any file nothing imported.
- The pattern passes when no `<Import` appears anywhere in the file, a commented-out one included; on failure Virgil quotes the pattern rather than the import it found.
- A repository with no root `Directory.Build.props` fails here as it fails ADR `0042`.
- `Directory.Build.targets` and `Directory.Packages.props` are separate files by MSBuild's design and are not judged.
- A repository with no .NET project is out of scope.
