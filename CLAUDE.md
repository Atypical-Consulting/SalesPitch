# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

SalesPitch is a .NET 11.0 CLI application that generates professional sales pitches using OpenAI (`gpt-6-luna` by default, set by `OpenAIServiceOptions:Model`). The application supports multiple languages (English, French, German, Spanish) and implements 11 different sales frameworks (AIDA, PAS, USP, etc.).

## Common Commands

### Build and Run
```bash
# Restore dependencies and build
dotnet restore
dotnet build --configuration Release

# Run the application
dotnet run --configuration Release --project src/SalesPitch

# Using the Isotope build (build.cs); no target lists them, CI runs `test publish`
dotnet run build.cs -- compile
```

### Development
```bash
# Build for development
dotnet build --configuration Debug --project src/SalesPitch

# Run tests
dotnet run build.cs -- test

# Publish for distribution
dotnet publish src/SalesPitch --configuration Release --self-contained --runtime osx-x64
```

## Architecture

### Core Components
- **Commands Layer** (`src/SalesPitch/Commands/`): Contains the main CLI command implementation using Spectre.Console.Cli
- **Services Layer** (`src/SalesPitch/Services/Language/`): Language-specific services implementing `ILanguageService` for internationalization
- **Infrastructure** (`src/SalesPitch/Infrastructure/`): Dependency injection adapters for Spectre.Console

### Web App (`SalesPitch.WebApp/`)
- Blazor Server UI on **DaisyBlazor**. Its components pass unknown parameters through as HTML attributes, so a wrong parameter name compiles: `PageTests` catches it.
- `Styles/main.css` declares the `salespitch` and `salespitch-dark` themes. The build compiles it to `wwwroot/css/app.css` (not committed) and downloads the Tailwind CLI the first time.

### Key Technologies
- **Spectre.Console**: Rich console UI framework for CLI interactions
- **OpenAI**: official OpenAI SDK, `ChatClient`
- **Microsoft.Extensions.DependencyInjection**: Dependency injection container
- **Isotope**: Build automation (`build.cs`)

### Configuration
- OpenAI API configuration in `appsettings.json`
- User Secrets recommended for API keys in development
- Language services factory pattern for multi-language support

### Sales Frameworks
The application implements 11 sales frameworks as an enum (`SalesPitchFramework`):
AIDA, PAS, USP, Features-Benefits, Storytelling, WIIFM, Youtility, FAB, HHE, SUSPENSE, Pixar

### Language Support
Multi-language architecture with dedicated service classes for each supported language, managed through `SpectreLanguageServiceFactory`.